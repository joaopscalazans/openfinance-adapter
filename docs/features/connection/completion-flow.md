# Completion Flow

## Overview

O **Completion Flow** é responsável por concluir o processo inicial de vinculação entre um usuário e uma instituição financeira.

A conclusão depende de uma confirmação externa enviada pelo provedor de Open Finance, indicando que o processo de conexão foi finalizado.

Essa confirmação é recebida através de um webhook, que inicia a validação junto ao provedor e a ativação da `Connection` pelo domínio.

A ativação é responsabilidade exclusiva do backend e depende da confirmação do provedor, da consistência com os detalhes já preenchidos na `Connection` e do cumprimento das invariantes do domínio.

---

## Completion Process

O processo de conclusão envolve três componentes principais:

- **Provider Webhook:** mecanismo utilizado pelo provedor para notificar a aplicação sobre eventos relacionados à conexão.
- **Connection:** entidade que representa o vínculo financeiro e contém `ProviderId` e `FinancialInstitutionId` preenchidos na etapa web antes de receber o `ExternalConnectionId` na ativação.
- **Provider:** serviço externo responsável por fornecer os dados atualizados do Item utilizados na correlação e validação da conexão. Atualmente, o provedor utilizado é a Pluggy.

### 1. Receive Webhook

O processo começa quando o provedor envia uma notificação informando que um evento relacionado à conexão ocorreu.

Atualmente, o evento utilizado para identificar o login bem-sucedido no vínculo é `item/login_succeeded`.

A API disponibiliza um endpoint específico para receber essas notificações.

Nesse momento, o sistema:

- Recebe a notificação enviada pelo provedor.
- Lê o corpo bruto e valida o header `X-Pluggy-Signature` antes de desserializar o JSON.
- Verifica o `clientId` e usa `eventId` como chave idempotente persistida.
- Identifica o tipo de evento recebido.
- Extrai o identificador externo do recurso (ex.: *Item ID* na Pluggy) e encaminha para a etapa de validação e conclusão.

O payload do webhook representa apenas o gatilho da notificação; suas informações isoladas não são consideradas suficientes para ativar a `Connection`.

**Resultado:** a notificação autenticada é aceita e o processamento idempotente da conclusão é iniciado.

O endpoint implementado é `POST /api/v1/webhooks/pluggy`. Nesta etapa somente `item/login_succeeded` é processado; `item/created` e os outros eventos são reconhecidos e ignorados. O processamento ocorre sincronamente, com deadline interno de oito segundos, sem fila ou worker obrigatório.

### Webhook Signature

A validação segue a especificação oficial Pluggy:

- Header: `X-Pluggy-Signature: t=<timestamp>,v1=<signature>`.
- Timestamp Unix em segundos; diferença máxima de cinco minutos.
- HMAC-SHA256 de `<timestamp textual>.<raw request body>`.
- Chave: secret completo do webhook, incluindo o prefixo `whsec_`.
- Comparação da assinatura em tempo constante.

JSON só é desserializado depois que a assinatura válida foi confirmada. Assinaturas inválidas retornam `401`; secret não configurado ou falha transitória de processamento retornam `503`.

### 2. Validate Completion

Após receber a notificação, o backend consulta os dados atualizados do vínculo diretamente no provedor e os correlaciona com a `Connection` interna.

Durante essa etapa, o sistema:

1. Consulta o Item diretamente na API do provedor utilizando o identificador externo recebido no webhook.
2. Verifica se o processo externo foi concluído com sucesso no provedor.
3. Usa o `clientUserId` do payload autenticado do evento — configurado com o `connectionId` dentro de `options` ao gerar o *Connect Token* — para recuperar a `Connection` correspondente. A consulta `GET /items/{itemId}` confirma os dados atuais do Item; não depende de `clientUserId` no retorno dessa consulta.
4. Verifica se a `Connection` já está em estado `ACTIVE` (tratando reentregas de forma idempotente sem executar nova transição).
5. Verifica se `ProviderId` e `FinancialInstitutionId` já foram persistidos na `Connection` pela etapa 4 do fluxo web (*Submit Connection Details*), que usa a sessão consumida anteriormente em `/access`:
   - **Condição de corrida (*race condition*):** caso o webhook `item/login_succeeded` chegue antes de a interface web concluir o envio dos detalhes (`ProviderId` / `FinancialInstitutionId` ainda nulos), a API **retorna `503 Service Unavailable`** para que a Pluggy execute seu mecanismo nativo de *retry* posteriormente.
6. Compara o conector retornado pelo Item com `FinancialInstitutionId` e confirma que `ProviderId` é `pluggy`.

Caso as informações sejam inconsistentes ou inválidas, a ativação não é realizada.

**Resultado:** a `Connection` está correlacionada via `clientUserId`, possui `ProviderId` e `FinancialInstitutionId` consistentes e está apta para ativação.

### 3. Activate Connection

Após a validação, o backend solicita a ativação da `Connection` por meio do domínio, que detém autoridade exclusiva sobre as transições de estado da entidade.

Nesse momento, o sistema:

- Invoca `Activate(externalConnectionId, updatedAt)` na entidade `Connection`.
- O domínio valida que a transição é permitida (`PENDING` -> `ACTIVE`), que `ProviderId` e `FinancialInstitutionId` já armazenados na entidade estão preenchidos e que o `ExternalConnectionId` recebido é válido.
- O domínio atribui `ExternalConnectionId`, atualiza o status para `ACTIVE` e atualiza `UpdatedAt`.
- A aplicação persiste a `Connection` atualizada.

A confirmação do provedor, isoladamente, não determina a ativação; a operação depende igualmente do cumprimento das regras de negócio estabelecidas pelo domínio.

**Resultado:** a `Connection` passa de `PENDING` para `ACTIVE`, com `ExternalConnectionId` persistido, tornando-se disponível para consultas financeiras.

---

## Failure Handling

Durante o processo de conclusão, diferentes situações podem impedir ou adiar a ativação da `Connection`:

| Situation | Expected Behavior |
|---|---|
| Webhook inválido | Rejeitar a requisição sem processar o evento. |
| Evento não reconhecido | Ignorar o evento sem executar a ativação. |
| Evento duplicado | Ignorar ou retornar sucesso sem produzir efeitos colaterais (processamento idempotente). |
| `Connection` não encontrada (ou `clientUserId` inválido) | Não realizar a ativação. |
| `Connection` ainda sem `ProviderId` / `FinancialInstitutionId` (*race condition* com a etapa web) | Retornar `503 Service Unavailable` para acionar o *retry* nativo da Pluggy. |
| Consulta ao provedor falhou | Não realizar a ativação e permitir nova tentativa (ex.: `503` / *retry*). |
| Informações inconsistentes | Não realizar a ativação. |
| `Connection` já em `ACTIVE` | Não executar uma nova transição (comportamento idempotente). |
| Provedor informa falha na conexão | Manter a `Connection` sem ativação. |

O processamento considera que notificações podem ser entregues mais de uma vez ou fora de ordem em relação ao callback do navegador.

---

## Responsibilities

A funcionalidade Completion possui responsabilidades distribuídas entre seus componentes:

| Component | Responsibility |
|---|---|
| Provider Webhook | Comunicar eventos relacionados ao processo de conexão e realizar *retry* nativo em respostas `503`. |
| Webhook API | Receber, autenticar e encaminhar as notificações, retornando os status HTTP adequados (incluindo `503` em *race condition*). |
| Provider Integration | Consultar o provedor e traduzir o estado atual do Item para modelos independentes de provedor. `clientUserId` é lido do payload autenticado do webhook, não da resposta `GET /items/{itemId}`. |
| Application | Orquestrar a correlação, garantir idempotência do handler e validar a consistência das informações antes de chamar o domínio. |
| Connection Domain | Validar as invariantes de `Activate(externalConnectionId, updatedAt)`, persistir `ExternalConnectionId` na transição e proteger o ciclo de vida. |

A interface web não possui autoridade para determinar o estado final da `Connection`.

Da mesma forma, o provedor não possui autoridade para modificar diretamente o estado interno da entidade.

A ativação é realizada exclusivamente pelo backend após a confirmação externa e a validação das regras de negócio.

---

## Important Considerations

### Webhook Idempotency

O provedor pode reenviar a mesma notificação diversas vezes — seja por falhas temporárias de rede, timeouts ou *retries* nativos provocados por `503 Service Unavailable`.

Por isso, o handler de webhook deve ser **estritamente idempotente**: o processamento repetido de um mesmo evento ou de uma `Connection` já ativada não deve gerar erros espúrios nem efeitos colaterais duplicados.

### Correlation Without Pre-Activation `ExternalConnectionId`

O domínio mantém `ExternalConnectionId` nulo durante o estado `PENDING` e o atribui apenas no momento de `Activate(...)`.

A correlação entre o Item criado no provedor e a `Connection` interna ocorre por meio do `clientUserId = connectionId` configurado na geração do *Connect Token* (no [Web Interface Flow](./web-interface-flow.md)) e incluído no payload autenticado dos eventos `item/*`.

O webhook somente ativa quando a consulta Pluggy retorna `status = UPDATED` e `executionStatus = SUCCESS` ou `PARTIAL_SUCCESS`. Em particular, `item/login_succeeded` é uma notificação de login bem-sucedido, não substitui a consulta do Item nem determina sozinho seu estado. Se o Item ainda estiver `UPDATING`, o endpoint retorna `503` para reentrega; estados permanentes incompatíveis são reconhecidos sem ativação.

### Session Independence

O processamento do webhook **não depende** de uma `ConnectionSession` ainda ativa no Redis. Mesmo que a sessão já tenha sido marcada como `CONSUMED` no acesso/geração do *Connect Token* (`POST /api/v1/connection-sessions/{sessionId}/access`) ou expirado após os 30 minutos, o `Completion Flow` conclui a ativação normalmente.

### Provider Independence

A lógica de conclusão na camada de Application e no Domínio não deve depender da estrutura de eventos ou dos modelos específicos da Pluggy.

A camada de infraestrutura/integração é responsável por interpretar o webhook, consultar o provedor e expor dados normalizados para a Application.

---

## Out of Scope / Future Work

Esta especificação cobre exclusivamente a ativação inicial de uma nova `Connection` (`PENDING` -> `ACTIVE` a partir do evento `item/login_succeeded`).

Ficam fora do escopo inicial, previstos como evolução futura:

- Fluxos de reautorização para conexões em estado `REQUIRES_REAUTHORIZATION`.
- Fluxos de encerramento via webhook para `DISCONNECTED`.
- Tratamento de outros eventos de webhook do provedor (como `item/updated`, `item/login_error`, `item/waiting_user_input` e `item/deleted`).

---

## Related Documentation

### Feature

- [Connection](./overview.md)
- [Initiation Flow](./initiation-flow.md)
- [Web Interface Flow](./web-interface-flow.md)

### Domain

- [Connection](../../domain/connection.md)
- [Connection Lifecycle](../../domain/connection-lifecycle.md)
- [Connection Rules](../../domain/connection-rules.md)
- [ConnectionSession](../../domain/connection-session.md)
- [ConnectionSession Lifecycle](../../domain/connection-session-lifecycle.md)
- [ConnectionSession Rules](../../domain/connection-session-rules.md)
