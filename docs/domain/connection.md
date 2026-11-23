# Connection

## Purpose

Representa o vínculo de um usuário da aplicação com uma **instituição financeira**, estabelecido e gerenciado por meio de um **provedor externo de Open Finance** (por exemplo, a Pluggy).

A conexão pertence conceitualmente ao **usuário** e à **instituição financeira**, não ao provedor. O provedor é apenas o intermediário técnico responsável por estabelecer e disponibilizar o acesso aos dados bancários.

### Exemplo prático de fluxo

1. **Início da Conexão:** O usuário inicia o processo de conexão (criando a `Connection` em estado `PENDING`). Neste momento inicial, a instituição financeira ainda pode não ser conhecida/confirmada.
2. **Intermediação:** O `OpenFinanceAdapter` utiliza o provedor externo (ex.: Pluggy) para iniciar o widget de autenticação bancária.
3. **Criação do Vínculo no Provedor:** O usuário escolhe a instituição financeira (ex.: Banco Inter), autentica-se, e a Pluggy cria o vínculo bancário (*Item*), retornando o identificador externo do *Item* e os dados do conector/instituição.
4. **Ativação e Armazenamento no Adapter:** O `OpenFinanceAdapter` ativa a `Connection` associando o identificador externo do provedor e o identificador confirmado da instituição financeira.
5. **Acesso aos Dados:** Posteriormente, o usuário pode consultar suas contas, saldos e transações utilizando a conexão já ativa, sem precisar realizar novamente o processo de autenticação.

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
| `FinancialInstitutionId` | Identifica a instituição financeira conectada (ex.: Banco Inter, Itaú, Nubank). Pode ser `null` durante `PENDING`, mas é obrigatório para ativação. |
| `ProviderId` | Identifica o provedor de Open Finance utilizado como intermediário técnico (ex.: Pluggy). Pode ser `null` durante `PENDING`, mas é obrigatório para ativação. |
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
- **Pré-condições de ativação:** Exigir `ProviderId`, `ExternalConnectionId` e `FinancialInstitutionId` válidos como pré-condições obrigatórias para transição para o estado `ACTIVE`.

O domínio não é responsável por:

- Conhecer os detalhes de implementação de um provedor concreto (ex.: APIs específicas da Pluggy).
- Gerar ou interpretar tokens de conexão específicos do provedor (ex.: Connect Tokens / Widgets).
- Receber ou interpretar webhooks de provedores.
- Realizar requisições de rede ou chamadas HTTP.
- Definir como os identificadores são gerados na infraestrutura.

---

## Decisions

1. **Identificadores na criação:** Uma conexão é criada no estado inicial `PENDING` sem identificador de instituição financeira (`FinancialInstitutionId` nulo), sem identificador externo (`ExternalConnectionId` nulo) e sem provedor (`ProviderId` nulo). A seleção da instituição bancária e a respectiva escolha do provedor de Open Finance ocorrem durante a interação do usuário no fluxo de conexão.
2. **Provedor como intermediário:** O provedor de Open Finance atua exclusivamente como facilitador do canal de acesso. A conexão não pertence ao provedor.
3. **Definição tardia do provedor:** Não é possível definir o `ProviderId` antes que o usuário selecione a instituição financeira, pois diferentes instituições podem ser atendidas por provedores distintos. O provedor só é associado à conexão na sua ativação.
4. **Condição para ativação:** A presença conjunta de um `ProviderId` válido, de um `ExternalConnectionId` válido e de um `FinancialInstitutionId` válido é obrigatória para mudar o status para `ACTIVE`. Essa validação é aplicada pelo domínio no método `Activate()`.
5. **Identificadores:** `UserId`, `FinancialInstitutionId`, `ProviderId` e `ExternalConnectionId` são tratados como identificadores opacos pelo domínio nesta versão.
