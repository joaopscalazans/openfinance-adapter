# Connection

## Purpose

Representa uma conexão entre um usuário da aplicação e um provedor de integração financeira.

A entidade pertence ao domínio do OpenFinanceAdapter. Ela descreve o vínculo e seu ciclo de vida sem conhecer os detalhes técnicos ou a identidade concreta do provedor utilizado.

## Entity

```text
Connection
    Id
    UserId
    ProviderId
    ExternalConnectionId
    Status
    CreatedAt
    UpdatedAt
```

### Attributes

| Attribute | Description |
|---|---|
| `Id` | Identificador interno da conexão. Sua geração/atribuição é responsabilidade externa à regra de negócio do domínio. |
| `UserId` | Identifica o usuário proprietário da conexão. |
| `ProviderId` | Identifica o provedor associado à conexão. O domínio não precisa conhecer qual provedor concreto esse identificador representa. |
| `ExternalConnectionId` | Identificador da conexão no sistema externo. É tratado como um identificador opaco pelo domínio. |
| `Status` | Estado atual da conexão dentro do seu ciclo de vida. |
| `CreatedAt` | Data e hora em que a conexão foi criada. |
| `UpdatedAt` | Data e hora da última alteração persistida na conexão. |


## Domain responsibilities

A entidade e o domínio são responsáveis por:

- Representar o vínculo entre usuário e provedor.
- Manter o estado atual da conexão.
- Proteger as regras válidas de transição de estado.
- Impedir alterações que violem as invariantes da conexão.
- Exigir `ExternalConnectionId` como pré-condição para ativação.

O domínio não é responsável por:

- Conhecer a Pluggy ou qualquer outro provedor concreto.
- Gerar ou interpretar tokens de conexão específicos de um provedor.
- Receber ou interpretar webhooks.
- Realizar requisições HTTP.
- Definir como os identificadores são gerados ou obtidos na infraestrutura.

## Decisions

As decisões abaixo foram tomadas durante a implementação:

1. **ExternalConnectionId na criação:** uma conexão pode ser criada sem identificador externo enquanto estiver `PENDING`. O campo é `null` até a ativação.
2. **Condição para ativação:** a presença de um `ExternalConnectionId` válido é obrigatória para mudar para `ACTIVE`. Essa validação é responsabilidade do domínio, aplicada no método `Activate()`.
3. **Identificadores:** `UserId`, `ProviderId` e `ExternalConnectionId` são `string`. Validações de não-vazio são aplicadas na entidade. Value Objects permanecem como decisão futura.
4. **Instituição financeira:** não faz parte da entidade `Connection` nesta versão. A decisão permanece aberta para modelagem futura.
