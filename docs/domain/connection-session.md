# ConnectionSession

## Purpose

Representa a **sessão temporária** criada para conduzir o processo de autenticação bancária e vinculação de uma instituição financeira a uma `Connection`.

A `ConnectionSession` atua como uma credencial efêmera e segura que permite ao usuário interagir com a interface web do OpenFinanceAdapter sem que o identificador interno da `Connection` seja exposto publicamente.

### Exemplo prático de fluxo

1. **Geração da Sessão:** O fluxo de inicialização ([Initiation Flow](../features/connection/initiation-flow.md)) cria uma `Connection` (em estado `PENDING`) e imediatamente gera uma `ConnectionSession` com status `ACTIVE` e validade de 30 minutos.
2. **Acesso do Usuário:** A aplicação cliente recebe o identificador da sessão através de uma URL de redirecionamento (ex.: `https://connect.example.com/session/{sessionId}`) e direciona o usuário para a interface web.
3. **Consumo no Acesso:** Ao solicitar `POST /api/v1/connection-sessions/{sessionId}/access`, a API valida que a sessão está `ACTIVE`, gera o *Connect Token* e a consome atomicamente (`ACTIVE` → `CONSUMED`). Se a geração do token falhar, a sessão permanece `ACTIVE`; somente a requisição que conseguir consumi-la recebe o token.
4. **Uso após o Consumo:** A sessão consumida permanece no Redis até o TTL original de 30 minutos, sem renovação, para que `/complete` e o encerramento via `onClose` recuperem a associação com a `Connection`. O `onClose` mantém a sessão como `CONSUMED`.
5. **Descarte e Invalidade:** Uma sessão consumida (`CONSUMED`), revogada (`REVOKED`) ou que tenha ultrapassado seu tempo de vida (`ExpiresAt`) não pode ser reutilizada para novo acesso/geração de token. Uma sessão `ACTIVE` invalidada ou substituída antes do consumo pode ser revogada (`REVOKED`).

---

## Entity

```text
ConnectionSession
    Id
    ConnectionId
    UserId
    Status
    CreatedAt
    ExpiresAt
    UpdatedAt
```

### Attributes

| Attribute | Description |
|---|---|
| `Id` | Identificador aleatório e opaco da sessão (chave de acesso web de alta entropia). Nunca expõe o ID interno da conexão. |
| `ConnectionId` | Identificador único da entidade `Connection` à qual a sessão está associada. Imutável. |
| `UserId` | Identificador do usuário titular da conexão e proprietário da sessão. Imutável. |
| `Status` | Estado atual da sessão dentro do seu ciclo de vida (`ACTIVE`, `CONSUMED`, `REVOKED`). |
| `CreatedAt` | Data e hora UTC em que a sessão foi gerada. |
| `ExpiresAt` | Data e hora UTC limite para utilização da sessão (`CreatedAt + 30 minutos`). |
| `UpdatedAt` | Data e hora UTC da última transição de estado da sessão. |

---

## Domain responsibilities

A entidade e o domínio são responsáveis por:

- **Proteger o identificador interno:** Assegurar que a interface web e o cliente trafeguem apenas um identificador opaco (`Id`), mantendo isolada a chave primária da `Connection`.
- **Garantia de integridade do vínculo:** Manter a associação estrita e imutável entre a sessão, a `ConnectionId` e o `UserId`.
- **Garantia de uso único:** Assegurar que uma sessão só possa transitar para `CONSUMED` uma única vez, impedindo ataques de replay ou duplicações de autorização.
- **Controle de validade temporal e de estado:** Fornecer métodos que avaliem se a sessão está ativa e dentro do prazo de validade (`IsValid(DateTime currentUtcTime)`).
- **Proteger o ciclo de vida:** Garantir que transições inválidas (ex.: reutilizar uma sessão já consumida ou revogada) sejam bloqueadas com exceções de domínio apropriadas.

O domínio não é responsável por:

- Definir como as chaves físicas são serializadas no Redis ou configurar tempo de vida (TTL) no mecanismo de infraestrutura.
- Construir ou formatar URLs HTTP de redirecionamento.
- Realizar chamadas de rede ou persistência de dados.

---

## Decisions

1. **Estado Inicial:** Toda `ConnectionSession` nasce obrigatoriamente no estado `ACTIVE`.
2. **Tempo de Vida Padrão:** O tempo de vida (TTL) de uma sessão é fixado no momento de sua criação como 30 minutos (`ExpiresAt = CreatedAt.AddMinutes(30)`).
3. **Opacidade:** O identificador da sessão (`Id`) é tratado como uma credencial opaca gerada com alta entropia pelo gerador da aplicação/infraestrutura.
4. **Imutabilidade de Titularidade:** `ConnectionId` e `UserId` são atribuídos na criação da sessão e jamais podem ser modificados.
5. **Uso Único:** Uma sessão consumida (`CONSUMED`) é terminal e não permite nova utilização nem transição posterior.
