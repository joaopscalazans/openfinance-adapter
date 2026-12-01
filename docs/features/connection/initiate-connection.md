# Initiate Connection

## Purpose

Responsável por iniciar o processo de conexão entre um usuário e uma instituição financeira.

Essa funcionalidade cria uma `Connection` com status `PENDING` e disponibiliza uma sessão temporária para que o usuário possa continuar o processo de autenticação por meio da interface web do OpenFinanceAdapter.

A aplicação consumidora não precisa conhecer ou implementar os detalhes do widget utilizado pelo provedor.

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

### 2. Connection Creation

O OpenFinanceAdapter recebe a solicitação e executa as seguintes operações:

1. Cria uma nova entidade `Connection` com status inicial `PENDING`, mantendo `ProviderId`, `FinancialInstitutionId` e `ExternalConnectionId` nulos.
2. Persiste a conexão no banco de dados.
3. Cria uma entidade `ConnectionSession` com status `ACTIVE` associada à conexão e a armazena no Redis com TTL de 30 minutos.

A instituição financeira e o provedor de Open Finance não são conhecidos neste momento. A instituição é escolhida pelo usuário durante a interação com o fluxo web. Antes da ativação, enquanto a conexão ainda está `PENDING`, `ProviderId` e `FinancialInstitutionId` são preenchidos conjuntamente via `SetProviderDetails(providerId, financialInstitutionId, updatedAt)`. Essa operação mantém o status em `PENDING`, atualiza `UpdatedAt` e permite substituir os dois valores em chamadas repetidas; ela não ativa a conexão.

### 3. Session Creation

A sessão permite que o usuário acesse a interface web responsável por conduzir o processo de autenticação.

Para a especificação completa da entidade e regras de transição, consulte:
- [ConnectionSession Domain](../domain/connection-session.md)
- [ConnectionSession Lifecycle](../domain/connection-session-lifecycle.md)
- [ConnectionSession Rules](../domain/connection-session-rules.md)

A sessão é armazenada **exclusivamente no Redis** e possui as seguintes características:

- **Armazenamento:** Exclusivo no Redis, sem persistência em banco relacional.
- **Status Inicial:** `ACTIVE`.
- **Expiração:** Tempo de vida (TTL) de **30 minutos**, gerenciado automaticamente pelo Redis.
- **Identificador:** Identificador opaco, aleatório e exclusivo que não expõe o identificador interno da conexão.
- **Payload da sessão salvo no Redis:**
  - `id`: identificador da sessão.
  - `connectionId`: identificador da conexão associada.
  - `userId`: identificador do usuário proprietário.
  - `status`: estado atual da sessão (`ACTIVE`).
  - `createdAt`: data e hora UTC da criação da sessão.
  - `expiresAt`: data e hora UTC de expiração da sessão.

### 4. Response

Após criar a conexão e sua sessão, o OpenFinanceAdapter retorna uma URL de redirecionamento.

> **Nota:** O formato da `redirectUrl` pode ser temporário/mockado inicialmente até a definição final da estratégia de roteamento e hospedagem da interface web.

**Response: 201 Created**

```json
{
    "connectionId": "conn_123",
    "redirectUrl": "https://connect.example.com/session/abc123"
}
```

---

## Responsibilities

### Client

- Solicitar a inicialização de uma conexão.
- Informar o identificador do usuário.
- Receber o identificador da conexão e a URL de redirecionamento.
- Redirecionar o usuário para a interface web.

### OpenFinanceAdapter API

- Validar a solicitação recebida.
- Criar e persistir a entidade `Connection` com status `PENDING` e identificadores externos/provedor nulos.
- Criar e persistir a sessão temporária exclusivamente no Redis com TTL de 30 minutos.
- Executar compensação em caso de falha no Redis.
- Disponibilizar a URL de redirecionamento.

---

## Expected Result

Ao finalizar a operação:

- Uma nova `Connection` deve estar persistida com status `PENDING` (sem `ProviderId`, `FinancialInstitutionId` e `ExternalConnectionId`).
- Uma sessão temporária deve estar armazenada no Redis associada à conexão.
- A aplicação consumidora deve possuir o `connectionId`.
- A aplicação consumidora deve possuir uma URL válida para redirecionamento.

A criação da conexão não significa que uma instituição financeira já foi conectada nem que um provedor específico foi fixado.

O preenchimento do provedor e da instituição, a definição do vínculo externo e a ativação acontecem posteriormente, após a confirmação no fluxo de autenticação. O preenchimento dos dois primeiros detalhes ocorre antes da ativação, que valida os valores armazenados na entidade e exige também o `ExternalConnectionId`.

---

## Error Scenarios

| Scenario                       | Expected behavior                                                                                                                                                                                                                                           |
| ------------------------------ | ----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Invalid request                | Reject the request.                                                                                                                                                                                                                                         |
| Connection persistence failure | Do not return a successful response.                                                                                                                                                                                                                        |
| Session creation failure (Redis)| Caso a gravação da sessão falhe após a persistência da `Connection`, o sistema tenta excluir a conexão. Se a exclusão funcionar, lança `ConnectionInitiationException`; se a exclusão também falhar, lança `AggregateException` contendo a falha ao salvar a sessão e a falha na compensação. |
| Session expiration             | The session must no longer allow continuation of the connection process.                                                                                                                                                                                    |

---

## Scope

Esta funcionalidade contempla exclusivamente a inicialização do processo de conexão.

Não faz parte deste escopo:

- Definição ou resolução do provedor (`ProviderId`).
- Estratégia dinâmica definitiva de montagem de URL de redirecionamento.
- Geração do Connect Token.
- Inicialização do widget do provedor.
- Autenticação na instituição financeira.
- Recebimento de webhooks.
- Ativação da conexão.
- Consulta de contas ou transações.

Essas operações pertencem às próximas etapas do ciclo de conexão.
