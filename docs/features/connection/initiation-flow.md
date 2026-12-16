# Initiation Flow

## Overview

Responsável por iniciar o processo de conexão entre um usuário da aplicação e uma instituição financeira.

Essa funcionalidade cria uma entidade `Connection` com status `PENDING` e disponibiliza uma sessão temporária (`ConnectionSession`) para que o usuário possa continuar o processo de autenticação por meio da interface web do OpenFinanceAdapter.

A aplicação consumidora não precisa conhecer ou implementar os detalhes do widget utilizado pelo provedor de Open Finance.

---

## Flow

### 1. Request

A aplicação consumidora solicita a inicialização de uma nova conexão.

**Endpoint:** `POST /api/v1/connections/init`

**Request:**

```json
{
    "userId": "user_123"
}
```

O identificador do usuário é utilizado para estabelecer a titularidade da conexão que será criada.

### 2. Connection Creation

O OpenFinanceAdapter recebe a solicitação e executa as seguintes operações:

1. Valida a solicitação recebida (rejeitando `userId` ausente ou vazio com `ValidationException` / HTTP `400 Bad Request`).
2. Cria uma nova entidade `Connection` com status inicial `PENDING`.
3. Mantém `ProviderId`, `FinancialInstitutionId` e `ExternalConnectionId` inicialmente nulos.
4. Persiste a `Connection` no banco de dados.

Neste momento, nenhuma instituição financeira foi selecionada e nenhum vínculo externo foi estabelecido.

A identificação da instituição financeira e do provedor acontece posteriormente, durante a interação do usuário com a interface web.

### 3. Session Creation

Após persistir a `Connection`, o sistema cria uma sessão temporária que permitirá ao usuário acessar a interface web.

A sessão é armazenada exclusivamente no Redis e possui as seguintes características:

| Property | Description |
|---|---|
| Armazenamento | Redis (sem persistência em banco relacional) |
| Status inicial | `ACTIVE` |
| TTL | 30 minutos |
| Identificador | Opaco, aleatório, de alta entropia e único |
| Associação | Uma `Connection` (`connectionId`) e um `User` (`userId`) |

**Payload da Session:**

```json
{
    "id": "session_abc123",
    "connectionId": "conn_123",
    "userId": "user_123",
    "status": "ACTIVE",
    "createdAt": "2026-11-30T10:00:00Z",
    "expiresAt": "2026-11-30T10:30:00Z",
    "updatedAt": "2026-11-30T10:00:00Z"
}
```

O identificador da sessão é utilizado como credencial de acesso à interface web e nunca deve expor o identificador interno da `Connection`.

Para a especificação completa da entidade e suas regras, consulte:

- [ConnectionSession](../../domain/connection-session.md)
- [ConnectionSession Lifecycle](../../domain/connection-session-lifecycle.md)
- [ConnectionSession Rules](../../domain/connection-session-rules.md)

### 4. Redirect URL Generation

Com a sessão criada, o OpenFinanceAdapter monta a URL que permitirá ao usuário acessar a interface web.

A URL contém o identificador opaco da `ConnectionSession` no caminho `/session/{sessionId}`, permitindo que a interface identifique a sessão e recupere o contexto da `Connection` associada junto à API.

**Exemplo:**

```text
https://connect.example.com/session/abc123
```

> **Nota:** A URL base da `redirectUrl` é configurável e pode utilizar um endereço temporário ou simulado até a definição final da estratégia de roteamento e hospedagem da interface web.

### 5. Response

Após concluir a criação da `Connection` e da `ConnectionSession`, o OpenFinanceAdapter retorna as informações necessárias para a aplicação consumidora.

**Response: 201 Created**

```json
{
    "connectionId": "conn_123",
    "redirectUrl": "https://connect.example.com/session/abc123"
}
```

A aplicação consumidora utiliza a URL para redirecionar o usuário à interface web.

---

## Responsibilities

### Client

- Solicitar a inicialização de uma conexão.
- Informar o identificador do usuário (`userId`).
- Receber o identificador da conexão (`connectionId`) e a URL de redirecionamento (`redirectUrl`).
- Redirecionar o usuário para a interface web.

### OpenFinanceAdapter API

- Validar a solicitação recebida.
- Criar e persistir a entidade `Connection` com status `PENDING` e `ProviderId`, `FinancialInstitutionId` e `ExternalConnectionId` nulos.
- Gerar um identificador opaco de sessão e persistir a `ConnectionSession` exclusivamente no Redis com TTL de 30 minutos.
- Executar compensação caso a gravação da sessão no Redis falhe.
- Construir e retornar a URL de redirecionamento (`/session/{sessionId}`).

---

## Expected Result

Ao finalizar a operação:

- Uma nova `Connection` está persistida com status `PENDING` (sem `ProviderId`, `FinancialInstitutionId` e `ExternalConnectionId`).
- Uma `ConnectionSession` temporária está armazenada no Redis associada à `Connection`.
- A aplicação consumidora possui o `connectionId` e uma `redirectUrl` válida para continuar o fluxo.

A inicialização não estabelece um vínculo financeiro nem representa a conclusão da autenticação. A `Connection` permanece em `PENDING` até que as próximas etapas sejam concluídas e as regras de negócio para ativação sejam satisfeitas.

---

## Error Scenarios

| Scenario | Expected Behavior |
|---|---|
| Solicitação inválida (`userId` vazio ou nulo) | Rejeitar a solicitação com `ValidationException` (HTTP `400 Bad Request`) sem criar uma `Connection`. |
| Falha ao persistir a `Connection` | Interromper a operação sem criar sessão nem retornar resposta de sucesso. |
| Falha ao criar a `ConnectionSession` (Redis) | Executar compensação excluindo a `Connection` recém-criada. Se a exclusão funcionar, lançar `ConnectionInitiationException`. |
| Falha na compensação | Lançar `AggregateException` contendo a falha ao salvar a sessão e a falha na compensação, retornando erro à aplicação consumidora. |

### Compensation Strategy

Caso a persistência da `Connection` seja concluída, mas a criação da `ConnectionSession` falhe no Redis, o sistema executa uma operação de compensação para evitar registros órfãos.

A compensação remove a `Connection` recém-criada (ainda em `PENDING` e não entregue ao cliente):

- Se a exclusão compensatória for bem-sucedida, o sistema lança `ConnectionInitiationException`.
- Se a exclusão compensatória também falhar, o sistema lança `AggregateException` agregando a exceção original da sessão e a exceção da compensação.

O sistema não retorna sucesso enquanto não conseguir disponibilizar ambos os recursos necessários para a continuidade do processo.

---

## Out of Scope

Esta etapa contempla exclusivamente a inicialização do processo de conexão.

Não faz parte deste escopo:

- Definição do provedor (`ProviderId`) ou da instituição financeira (`FinancialInstitutionId`).
- Geração do Connect Token (com `clientUserId = connectionId`).
- Renderização ou interação com a interface web e o widget do provedor.
- Autenticação na instituição financeira.
- Consumo (`CONSUMED`) ou revogação (`REVOKED`) da sessão.
- Conclusão da interação web, validação do Item e ativação da `Connection` (`ExternalConnectionId`).
- Consulta de contas, saldos ou transações.

Essas operações pertencem às etapas descritas em [Web Interface Flow](./web-interface-flow.md) e [Completion Flow](./completion-flow.md).

---

## Related Documentation

### Feature

- [Connection](./overview.md)
- [Web Interface Flow](./web-interface-flow.md)
- [Completion Flow](./completion-flow.md)

### Domain

- [Connection](../../domain/connection.md)
- [Connection Lifecycle](../../domain/connection-lifecycle.md)
- [Connection Rules](../../domain/connection-rules.md)
- [ConnectionSession](../../domain/connection-session.md)
- [ConnectionSession Lifecycle](../../domain/connection-session-lifecycle.md)
- [ConnectionSession Rules](../../domain/connection-session-rules.md)
