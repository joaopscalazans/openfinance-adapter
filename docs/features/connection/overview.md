# Connection

## Overview

A funcionalidade **Connection** é responsável por gerenciar o processo de vinculação entre um usuário da aplicação e uma instituição financeira através de um provedor de Open Finance.

O processo permite que o usuário autorize o acesso às suas informações financeiras por meio de uma interface de autenticação disponibilizada pelo provedor.

A funcionalidade é organizada em três etapas principais:

1. **Initiate Connection:** inicia o processo e prepara os recursos necessários para a autenticação.
2. **Web Interface:** conduz a interação do usuário com o provedor e fornece os detalhes de provedor/instituição para a `Connection`.
3. **Complete Connection:** processa a confirmação assíncrona do provedor via webhook e verifica se a `Connection` atende às regras de negócio para ser ativada.

Essas etapas representam um único processo contínuo, desde a solicitação inicial até a disponibilização do vínculo financeiro para consultas posteriores.

---

## Connection Process

O processo de conexão envolve três componentes principais:

- **Connection:** representa o vínculo financeiro que está sendo estabelecido.
- **ConnectionSession:** representa uma sessão temporária que permite ao usuário acessar e utilizar a interface web.
- **Provider:** serviço externo responsável por conduzir a autenticação junto à instituição financeira. Atualmente, o provedor utilizado é a Pluggy.

### 1. Initiate Connection

O processo começa quando a aplicação solicita a criação de uma nova conexão para determinado usuário (`POST /api/v1/connections/init`).

Nesse momento, o sistema:

- Cria uma entidade `Connection` com status `PENDING`.
- Mantém `ProviderId`, `FinancialInstitutionId` e `ExternalConnectionId` inicialmente nulos.
- Persiste a `Connection`.
- Cria uma `ConnectionSession` associada à `Connection` com status `ACTIVE`.
- Armazena a sessão temporária exclusivamente no Redis, com TTL de 30 minutos.
- Disponibiliza uma URL no formato `/session/{sessionId}` para acessar a interface web.

A instituição financeira ainda não é conhecida, pois será escolhida pelo usuário durante a interação com a interface.

**Resultado:** uma `Connection` pendente e uma sessão temporária são criadas, permitindo que o usuário continue o processo.

Documentação: [Initiation Flow](./initiation-flow.md).

### 2. Web Interface

Após a inicialização, o usuário é direcionado para a interface web do OpenFinanceAdapter (`/session/{sessionId}`).

Essa interface é responsável por conduzir a interação do usuário com o provedor de Open Finance.

Durante essa etapa:

- A sessão recebida pela URL é validada junto à API.
- A API solicita ao provedor os recursos de inicialização do widget (no caso da Pluggy, o *Connect Token*), enviando `clientUserId = connectionId` para permitir a correlação do vínculo no provedor com a `Connection` interna.
- Ao acessar `POST /api/v1/connection-sessions/{sessionId}/access`, a API valida a sessão `ACTIVE`, gera o *Connect Token* e consome a sessão atomicamente (`ACTIVE` → `CONSUMED`). A sessão permanece no Redis até o TTL original de 30 minutos para que `/complete` e o encerramento via `onClose` possam recuperar a associação com a `Connection`.
- O usuário acessa o widget disponibilizado pela Pluggy, seleciona sua instituição financeira e realiza a autenticação e autorização.
- Ao concluir a interação (`onSuccess`), a interface comunica-se com a API (via BFF) enviando as informações obtidas no widget.
- A API recupera a sessão já `CONSUMED`, verifica a correspondência com a `Connection` e registra os detalhes da instituição, mantendo o status da `Connection` em `PENDING`.
- Caso o usuário feche/cancele o widget antes da conclusão (`onClose`), a sessão permanece `CONSUMED` e a API transiciona a `Connection` de `PENDING` para `DISCONNECTED`. `REVOKED` aplica-se a sessões ativas invalidadas ou substituídas antes do consumo.

O `ExternalConnectionId` permanece nulo durante `PENDING` e só é atribuído no momento da ativação pelo domínio (`Activate`).

**Resultado:** a `Connection` passa a possuir os detalhes do provedor e da instituição preenchidos em `PENDING`; a sessão já foi consumida no acesso/geração do *Connect Token* e o processo aguarda a confirmação do provedor via webhook.

Documentação: [Web Interface Flow](./web-interface-flow.md).

### 3. Complete Connection

A conclusão da conexão depende da confirmação enviada pelo provedor através de webhooks (atualmente `item/login_succeeded`).

O webhook representa a confirmação externa de que o processo de autenticação foi concluído.

Ao receber essa notificação, o OpenFinanceAdapter:

- Recebe, autentica e interpreta o evento enviado pelo provedor de forma idempotente.
- Consulta o Item diretamente na API do provedor usando o identificador externo recebido no evento.
- Utiliza o `clientUserId` (= `connectionId`) retornado pelo provedor para identificar a `Connection` correspondente.
- Verifica se `ProviderId` e `FinancialInstitutionId` já foram persistidos na `Connection`; caso ainda não tenham sido (cenário de *race condition* com a etapa web), retorna `503 Service Unavailable` para acionar o *retry* nativo do provedor.
- Verifica se a operação externa foi concluída com sucesso e valida a consistência entre os dados do provedor e os dados da `Connection`.
- Executa `Activate(externalConnectionId, updatedAt)` no domínio, gravando o `ExternalConnectionId` e atualizando o status da `Connection` para `ACTIVE`.

A ativação é responsabilidade exclusiva do backend e não da interface web.

Uma `Connection` somente pode ser considerada ativa quando possuir todas as informações obrigatórias (`ProviderId`, `FinancialInstitutionId` e `ExternalConnectionId`) e atender às regras de negócio estabelecidas pelo domínio.

**Resultado:** a `Connection` passa de `PENDING` para `ACTIVE`, tornando-se disponível para consultas financeiras.

Documentação: [Completion Flow](./completion-flow.md).

---

## Connection Lifecycle

A entidade `Connection` possui um ciclo de vida próprio, independente da sessão utilizada durante o processo de autenticação.

Seus principais estados são:

| Status | Description |
|---|---|
| `PENDING` | Processo iniciado, aguardando a confirmação e conclusão da conexão. |
| `ACTIVE` | Vínculo estabelecido e disponível para consultas. |
| `REQUIRES_REAUTHORIZATION` | O vínculo precisa de uma nova autorização do usuário. |
| `DISCONNECTED` | Vínculo encerrado permanentemente. |

Uma `Connection` pode possuir `ProviderId` e `FinancialInstitutionId` preenchidos enquanto permanece em `PENDING`.

O preenchimento dessas informações não representa, por si só, a conclusão do processo.

A transição para `ACTIVE` depende da confirmação do provedor, da validação de consistência e do cumprimento das regras de negócio no método `Activate`.

Consulte [Connection Lifecycle](../../domain/connection-lifecycle.md) para conhecer as transições permitidas.

---

## Connection Session

A `ConnectionSession` representa uma autorização temporária que permite ao usuário acessar e utilizar a interface web durante o processo de conexão.

Ela está associada a uma única `Connection` e possui validade de 30 minutos.

Suas principais responsabilidades são:

- Permitir o acesso à interface web sem expor o identificador interno da `Connection`.
- Identificar a `Connection` associada ao processo.
- Controlar a validade e a utilização da sessão (`ACTIVE`, `CONSUMED`, `REVOKED`).
- Impedir a reutilização de sessões expiradas, consumidas ou revogadas.

A sessão possui um ciclo de vida independente da `Connection`: é consumida atomicamente no acesso/geração do *Connect Token* em `/access` e permanece no Redis até o TTL original de 30 minutos. O `onClose` não altera seu estado; uma sessão ativa invalidada ou substituída antes do consumo pode ser revogada (`REVOKED`).

Sua validade controla o acesso ao fluxo web, não a ativação da `Connection`. Portanto, o processamento do webhook não depende de uma sessão ainda ativa.

Consulte [ConnectionSession](../../domain/connection-session.md) para conhecer sua estrutura e responsabilidades.

---

## After Connection Activation

Após a ativação, a `Connection` passa a representar um vínculo financeiro estabelecido com a instituição financeira.

A aplicação pode utilizar o OpenFinanceAdapter para consultar as informações disponibilizadas pelo provedor.

Entre as operações previstas estão:

- Consulta das contas vinculadas à instituição financeira.
- Consulta de saldos.
- Consulta do histórico de transações.

Essas operações utilizam a `Connection` previamente estabelecida, sem exigir que o usuário repita o processo de autenticação a cada consulta.

---

## Responsibilities

A funcionalidade Connection possui responsabilidades distribuídas entre suas etapas:

| Component | Responsibility |
|---|---|
| Initiate Connection | Criar a `Connection` (`PENDING`) e preparar a `ConnectionSession` temporária no Redis. |
| Web Interface | Conduzir a autenticação no widget, solicitar o Connect Token com `clientUserId = connectionId` e enviar os detalhes de provedor/instituição à API. |
| Connection API | Validar e consumir atomicamente a sessão em `/access`, registrar os detalhes da instituição em `/complete` e, em `onClose`, manter a sessão `CONSUMED` enquanto transiciona a `Connection` de `PENDING` para `DISCONNECTED`. |
| Provider Webhook | Comunicar a confirmação externa do processo de autenticação. |
| Connection Domain | Garantir a integridade dos dados e validar as invariantes necessárias para a ativação (`Activate`). |

A interface web não possui autoridade para determinar o estado final da `Connection`.

A ativação é realizada exclusivamente pelo backend após a confirmação do provedor e a validação das regras de negócio.

---

## Related Documentation

### Feature

- [Initiation Flow](./initiation-flow.md)
- [Web Interface Flow](./web-interface-flow.md)
- [Completion Flow](./completion-flow.md)

### Domain

- [Connection](../../domain/connection.md)
- [Connection Lifecycle](../../domain/connection-lifecycle.md)
- [Connection Rules](../../domain/connection-rules.md)
- [ConnectionSession](../../domain/connection-session.md)
- [ConnectionSession Lifecycle](../../domain/connection-session-lifecycle.md)
- [ConnectionSession Rules](../../domain/connection-session-rules.md)
