# Connection

## Purpose

Representa o vínculo de um usuário da aplicação com uma **instituição financeira**, estabelecido e gerenciado por meio de um **provedor externo de Open Finance** (por exemplo, a Pluggy).

A conexão pertence conceitualmente ao **usuário** e à **instituição financeira**, não ao provedor. O provedor é apenas o intermediário técnico responsável por estabelecer e disponibilizar o acesso aos dados bancários.

### Exemplo prático de fluxo

1. **Início da Conexão:** O usuário inicia o processo de conexão (criando a `Connection` em estado `PENDING`). Neste momento inicial, a instituição financeira ainda pode não ser conhecida/confirmada.
2. **Intermediação:** O `OpenFinanceAdapter` utiliza o provedor externo (ex.: Pluggy) para iniciar o widget de autenticação bancária.
3. **Criação do Vínculo no Provedor:** O usuário escolhe a instituição financeira (ex.: Banco Inter), autentica-se, e a Pluggy cria o vínculo bancário (*Item*), retornando o identificador externo do *Item* e os dados do conector/instituição.
4. **Preenchimento dos detalhes:** Enquanto a conexão ainda está `PENDING`, o `OpenFinanceAdapter` preenche conjuntamente `ProviderId` e `FinancialInstitutionId`. Esse preenchimento atualiza `UpdatedAt`, mantém o status em `PENDING` e pode ser repetido para substituir ambos os valores.
5. **Ativação e Armazenamento no Adapter:** O `OpenFinanceAdapter` ativa a `Connection` passando o identificador externo do provedor. `Activate(externalConnectionId, updatedAt)` valida internamente se `ProviderId` e `FinancialInstitutionId` já armazenados na entidade estão preenchidos antes de mudar o status para `ACTIVE`.
6. **Acesso aos Dados:** Posteriormente, o usuário pode consultar suas contas, saldos e transações utilizando a conexão já ativa, sem precisar realizar novamente o processo de autenticação.

---

## Entity

```text
Connection
    Id
    UserId
    FinancialInstitutionId
    InstitutionName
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
| `FinancialInstitutionId` | Identifica a instituição financeira conectada (ex.: Banco Inter, Itaú, Nubank). Pode ser `null` durante `PENDING` até o preenchimento conjunto com `ProviderId`; é validado internamente por `Activate(...)` e obrigatório para ativação. |
| `InstitutionName` | Nome de apresentação da instituição financeira, armazenado como informação complementar. **Não** é obrigatório para a ativação (`Activate(...)` não o exige). |
| `ProviderId` | Identifica o provedor de Open Finance utilizado como intermediário técnico (ex.: Pluggy). Pode ser `null` durante `PENDING` até o preenchimento conjunto com `FinancialInstitutionId`; é validado internamente por `Activate(...)` e obrigatório para ativação. |
| `ExternalConnectionId` | Identificador da conexão no sistema do provedor (ex.: *Item ID* na Pluggy). É tratado como um identificador opaco pelo domínio. Obrigatório para ativação. |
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
- **Preenchimento dos detalhes:** Permitir preencher ou atualizar conjuntamente `ProviderId` e `FinancialInstitutionId` via `SetProviderDetails(...)` somente enquanto a conexão estiver `PENDING`. `InstitutionName` é informação complementar, não obrigatória para `Activate(...)`; a operação, a persistência e as camadas de Application/testes deverão ser avaliadas e atualizadas para contemplar seu registro. A assinatura final permanece sujeita a essa atualização. A operação mantém o status em `PENDING`, atualiza `UpdatedAt` e, após sair desse status, lança `InvalidConnectionOperationException`.
- **Pré-condições de ativação:** Exigir `ProviderId`, `ExternalConnectionId` e `FinancialInstitutionId` válidos para transição para o estado `ACTIVE`. `Activate(externalConnectionId, updatedAt)` recebe apenas `ExternalConnectionId` e `UpdatedAt` e valida os valores de `ProviderId` e `FinancialInstitutionId` já armazenados na entidade.

O domínio não é responsável por:

- Conhecer os detalhes de implementação de um provedor concreto (ex.: APIs específicas da Pluggy).
- Gerar ou interpretar tokens de conexão específicos do provedor (ex.: Connect Tokens / Widgets).
- Consultar APIs de provedores ou determinar o resultado de uma autenticação.
- Realizar requisições de rede ou chamadas HTTP.
- Definir como os identificadores são gerados na infraestrutura.

---

## Decisions

1. **Identificadores na criação:** Uma conexão é criada no estado inicial `PENDING` sem identificador de instituição financeira (`FinancialInstitutionId` nulo), sem identificador externo (`ExternalConnectionId` nulo) e sem provedor (`ProviderId` nulo). A seleção da instituição bancária e a respectiva escolha do provedor de Open Finance ocorrem durante a interação do usuário no fluxo de conexão.
2. **Provedor como intermediário:** O provedor de Open Finance atua exclusivamente como facilitador do canal de acesso. A conexão não pertence ao provedor.
3. **Preenchimento dos detalhes:** Após a seleção da instituição financeira, `ProviderId` e `FinancialInstitutionId` são definidos ou atualizados conjuntamente por uma operação própria enquanto a conexão está `PENDING`. `InstitutionName` pode ser armazenado como informação complementar e não é obrigatório para `Activate(...)`; a atualização de `SetProviderDetails(...)`, da persistência, da Application e dos testes para contemplá-lo deverá ser avaliada. Essa operação não muda o status e atualiza `UpdatedAt`; após sair de `PENDING`, novas tentativas lançam uma exceção de domínio.
4. **Condição para ativação:** A presença conjunta de um `ProviderId` válido, de um `ExternalConnectionId` válido e de um `FinancialInstitutionId` válido é obrigatória para mudar o status para `ACTIVE`. `Activate(externalConnectionId, updatedAt)` recebe `ExternalConnectionId` e `UpdatedAt` e valida internamente os valores de `ProviderId` e `FinancialInstitutionId` armazenados na entidade. A ativação a partir de `REQUIRES_REAUTHORIZATION` continua permitida com os detalhes já existentes.
5. **Identificadores:** `UserId`, `FinancialInstitutionId`, `ProviderId` e `ExternalConnectionId` são tratados como identificadores opacos pelo domínio nesta versão.
