# Connection

## Purpose

Representa o vínculo de um usuário da aplicação com uma **instituição financeira**, estabelecido e gerenciado por meio de um **provedor externo de Open Finance** (por exemplo, a Pluggy).

A conexão pertence conceitualmente ao **usuário** e à **instituição financeira**, não ao provedor. O provedor é apenas o intermediário técnico responsável por estabelecer e disponibilizar o acesso aos dados bancários.

### Exemplo prático de fluxo

1. **Início da Conexão:** O usuário escolhe conectar sua conta de uma instituição financeira (ex.: Banco Inter).
2. **Intermediação:** O `OpenFinanceAdapter` utiliza o provedor externo (ex.: Pluggy) para iniciar e autenticar essa conexão.
3. **Criação do Vínculo no Provedor:** A Pluggy cria um registro de conexão bancária (*Item*) e retorna seu identificador externo.
4. **Armazenamento no Adapter:** O `OpenFinanceAdapter` armazena esse identificador associado à sua entidade `Connection`, mantendo a referência do usuário, da instituição financeira conectada e do provedor utilizado.
5. **Acesso aos Dados:** Posteriormente, o usuário pode consultar suas contas, saldos e transações utilizando a conexão já estabelecida, sem precisar realizar novamente o processo de autenticação enquanto ela estiver ativa.

---

## Entity

```text
Connection
    Id
    UserId
    FinancialInstitutionId
    ProviderId
    ExternalConnectionId
    Status
    CreatedAt
    UpdatedAt
```

### Attributes

| Attribute | Description |
|---|---|
| `Id` | Identificador interno único da conexão gerado pela aplicação. |
| `UserId` | Identifica o usuário proprietário da conexão. |
| `FinancialInstitutionId` | Identifica a instituição financeira conectada (ex.: Banco Inter, Itaú, Nubank). |
| `ProviderId` | Identifica o provedor de Open Finance utilizado como intermediário técnico (ex.: Pluggy). |
| `ExternalConnectionId` | Identificador da conexão no sistema do provedor (ex.: *Item ID* na Pluggy). É tratado como um identificador opaco pelo domínio. |
| `Status` | Estado atual da conexão dentro do seu ciclo de vida. |
| `CreatedAt` | Data e hora em que a conexão foi criada. |
| `UpdatedAt` | Data e hora da última alteração persistida na conexão. |

---

## Domain responsibilities

A entidade e o domínio são responsáveis por:

- **Representar o vínculo:** Expressar o relacionamento entre o usuário e a instituição financeira através do provedor intermediário.
- **Identificar os participantes:** Manter a referência ao usuário proprietário e à instituição financeira conectada.
- **Rastreabilidade técnica:** Manter a referência ao provedor utilizado e armazenar o identificador externo da conexão gerado por ele.
- **Controle de ciclo de vida:** Manter o estado atual da conexão (`Status`) e proteger as regras válidas de transição de estado.
- **Garantia de invariantes:** Impedir alterações que violem as invariantes da conexão.
- **Pré-condição de ativação:** Exigir `ExternalConnectionId` válido como pré-condição obrigatória para transição para o estado `ACTIVE`.

O domínio não é responsável por:

- Conhecer os detalhes de implementação de um provedor concreto (ex.: APIs específicas da Pluggy).
- Gerar ou interpretar tokens de conexão específicos do provedor (ex.: Connect Tokens / Widgets).
- Receber ou interpretar webhooks de provedores.
- Realizar requisições de rede ou chamadas HTTP.
- Definir como os identificadores são gerados na infraestrutura.

---

## Decisions

1. **Instituição financeira como parte integrante:** A identificação da instituição financeira conectada (`FinancialInstitutionId`) é elemento conceitual obrigatório de `Connection`, visto que o vínculo existe formalmente entre o usuário e a instituição bancária.
2. **Provedor como intermediário:** O provedor de Open Finance atua exclusivamente como facilitador do canal de acesso. A conexão não pertence ao provedor.
3. **ExternalConnectionId na criação:** Uma conexão pode ser criada no estado `PENDING` antes que o provedor retorne o identificador externo definitivo. O campo permanece `null` até a confirmação/ativação.
4. **Condição para ativação:** A presença de um `ExternalConnectionId` válido é obrigatória para mudar o status para `ACTIVE`. Essa validação é aplicada pelo domínio no método `Activate()`.
5. **Identificadores:** `UserId`, `FinancialInstitutionId`, `ProviderId` e `ExternalConnectionId` são tratados como identificadores opacos pelo domínio nesta versão.
