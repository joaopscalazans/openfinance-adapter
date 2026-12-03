# Completion Flow

## Overview

O **Completion Flow** valida e ativa uma `Connection` após a conclusão do widget pelo usuário. A interface envia os detalhes da instituição e o `externalId` recebido do widget em uma única chamada; a API consulta o Item atual na Pluggy e executa a transição de domínio antes de responder.

## Completion Process

O fluxo é iniciado por `POST /api/v1/connection-sessions/{sessionId}/complete`, com os campos:

```json
{
  "provider": "pluggy",
  "institutionId": "42",
  "institutionName": "Institution",
  "externalId": "item-id"
}
```

O `externalId` é o ID do Item recebido em `onSuccess`; ele é encaminhado pelo BFF e tratado como identificador opaco fora da integração com o provedor.

### 1. Associate the Connection

A API recupera a `ConnectionSession` pelo `sessionId` e exige que ela esteja `CONSUMED`, ainda dentro do TTL. O `connectionId` associado à sessão identifica a Connection a concluir. Sessões inexistentes ou expiradas retornam `404`; sessões revogadas retornam `410`; sessões ainda não consumidas retornam `409`.

### 2. Validate the Provider Item

O caso de uso consulta `GET /items/{externalId}` na Pluggy e só continua se:

- O Item existe e seu ID corresponde ao `externalId` recebido.
- O `connector.id` corresponde ao `institutionId` informado.
- O provedor é `pluggy`.
- O Item está em `UPDATED` e seu `executionStatus` é `SUCCESS` ou `PARTIAL_SUCCESS`.

Um Item ausente, incompatível ou com estado final malsucedido é rejeitado sem persistir os detalhes (`400`). Enquanto o Item estiver em `UPDATING`, a API retorna `503` para permitir nova tentativa da interface. Falhas de comunicação com o provedor também retornam `503`.

### 3. Activate the Connection

Após validar o Item, a Application aplica os detalhes da instituição através de `SetProviderDetails(...)`, invoca `Activate(externalId, updatedAt)` e persiste a Connection. Assim, os detalhes e a ativação são gravados juntos em uma única atualização da entidade. O domínio continua sendo responsável por validar as transições permitidas e as invariantes de ativação.

Uma submissão repetida com os mesmos detalhes e `externalId` para uma Connection já ativa é idempotente e retorna sucesso. Valores divergentes ou uma alteração concorrente incompatível resultam em `409`.

**Resultado:** a Connection passa de `PENDING` para `ACTIVE`, com `ProviderId`, `FinancialInstitutionId`, `InstitutionName` e `ExternalConnectionId` persistidos.

## Failure Handling

| Situação | Comportamento |
|---|---|
| Sessão inexistente ou expirada | `404`; não consultar o provedor nem alterar a Connection. |
| Sessão revogada | `410`; não alterar a Connection. |
| Sessão ainda não consumida | `409`; não alterar a Connection. |
| Dados obrigatórios ausentes ou provedor não suportado | `400`; não consultar o provedor. |
| Item inexistente, ID/conector incompatível ou estado malsucedido | `400`; não persistir detalhes nem ativar. |
| Item em processamento (`UPDATING`) | `503`; permitir uma nova tentativa. |
| Provedor indisponível ou consulta expirada | `503`; não persistir detalhes nem ativar. |
| Connection alterada por outra operação | `409`, salvo repetição idempotente da mesma ativação. |

O endpoint aplica um prazo de oito segundos à consulta externa. O navegador comunica ao usuário qualquer falha de conclusão e não determina o estado final da Connection.

## Responsibilities

| Componente | Responsabilidade |
|---|---|
| Web Interface | Enviar details + `externalId` após o callback `onSuccess` e apresentar o resultado da API. |
| API/BFF | Encaminhar a solicitação e traduzir erros para respostas apropriadas. |
| Application | Associar a sessão à Connection, consultar o provedor, validar os dados e orquestrar a ativação. |
| Provider Integration | Buscar o Item Pluggy e expor um modelo normalizado para a Application. |
| Connection Domain | Validar transição de estado e invariantes no método `Activate(...)`. |

## Related Documentation

- [Connection](./overview.md)
- [Initiation Flow](./initiation-flow.md)
- [Web Interface Flow](./web-interface-flow.md)
- [Connection Lifecycle](../../domain/connection-lifecycle.md)
- [Connection Rules](../../domain/connection-rules.md)
