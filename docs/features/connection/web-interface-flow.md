# Web Interface Flow

## Overview

A **Web Interface** é responsável por conduzir a interação do usuário durante o processo de autenticação junto a uma instituição financeira.

Ela faz parte do OpenFinance.Adapter e funciona como uma camada de apresentação e integração entre o usuário e os provedores de Open Finance.

Seu principal objetivo é abstrair a complexidade de integração dos provedores, permitindo que a aplicação principal simplesmente redirecione o usuário para uma interface disponibilizada pelo adapter.

A aplicação principal não precisa conhecer:
- Qual provedor está sendo utilizado.
- Como o widget de autenticação é inicializado.
- Como funciona a comunicação com o provedor.
- Quais informações são necessárias para preparar a `Connection` para ativação.

A Web Interface é organizada como uma aplicação independente, responsável pela apresentação e comunicação com a API do OpenFinance.Adapter.

Atualmente, utiliza ASP.NET Core Razor Pages e JavaScript, permitindo integrar os widgets disponibilizados pelos provedores sem introduzir dependências desnecessárias de frontend.

---

## Architecture

A Web Interface possui responsabilidades distintas das demais partes do OpenFinance.Adapter.

Ela não implementa regras de negócio, não gerencia diretamente as entidades do domínio e não possui acesso direto aos mecanismos de persistência.

Sua responsabilidade é conduzir a interação do usuário e encaminhar as informações necessárias para a API.

### Components

A aplicação é organizada em três componentes principais:

| Component | Responsibility |
|---|---|
| Razor Pages | Disponibilizar e renderizar a interface utilizada pelo usuário. |
| BFF | Intermediar a comunicação entre o navegador e a API do OpenFinance.Adapter. |
| Provider Integration | Encapsular a integração específica com o widget de cada provedor. |

### Communication

A comunicação entre os componentes segue o seguinte fluxo:

```text
                 User Browser
                      |
                      | HTTPS
                      v
               ┌──────────────┐
               │     Web      │
               │              │
               │ Razor Pages  │
               │ BFF          │
               │ JavaScript   │
               └──────┬───────┘
                      |
                      | Internal HTTP
                      v
               ┌──────────────┐
               │     API      │
               │              │
               │ Application  │
               │ Domain       │
               │ Infrastructure
               └──────────────┘
```

O navegador comunica-se exclusivamente com a aplicação Web.

A Web, por sua vez, utiliza HTTP para consumir os endpoints disponibilizados pela API.

Essa separação permite que a API permaneça independente da tecnologia utilizada para apresentar a interface.

### Responsibilities

A Web Interface é responsável por:

- Receber o usuário através da URL de conexão (`/session/{sessionId}`).
- Solicitar à API a validação da sessão antes de disponibilizar a interface.
- Gerenciar o contexto da interação durante o processo.
- Solicitar os dados necessários para inicializar o widget.
- Integrar o widget disponibilizado pelo provedor.
- Encaminhar as informações recebidas (`onSuccess`) ou sinalizar cancelamento (`onClose`) para a API.
- Apresentar o resultado do processo ao usuário.

A Web Interface não é responsável por:

- Criar ou ativar `Connection` diretamente.
- Aplicar regras de negócio do domínio.
- Gerenciar a persistência das `Connection`.
- Acessar diretamente o Redis ou PostgreSQL.
- Armazenar credenciais dos provedores.
- Determinar o resultado definitivo da autenticação.

---

## Connection Flow

A interação com a Web Interface é organizada em quatro etapas principais:

1. **Access Interface:** recebe o usuário em `/session/{sessionId}` e valida a `ConnectionSession`.
2. **Initialize Widget:** prepara os recursos necessários para inicializar o widget (incluindo `clientUserId = connectionId`).
3. **Provider Interaction:** conduz a interação entre o usuário e o provedor.
4. **Submit Connection Details:** encaminha as informações obtidas para a API e consome a sessão.

Essas etapas dão continuidade ao processo iniciado em [Initiation Flow](./initiation-flow.md).

### 1. Access Interface

O processo começa quando a aplicação principal redireciona o usuário para a URL disponibilizada durante a inicialização da `Connection`.

A URL contém o identificador opaco da `ConnectionSession`.

**Endpoint:**

```http
GET /session/{sessionId}
```

Ao receber a solicitação, a Web:

- Recebe o identificador da sessão.
- Encaminha uma solicitação à API para validar a `ConnectionSession`.
- Aguarda a confirmação de que a sessão existe, está `ACTIVE` e dentro do prazo de validade (`ExpiresAt`).
- Estabelece o contexto necessário para as próximas interações.
- Disponibiliza a página de conexão.

Caso a sessão seja inválida, expirada, consumida (`CONSUMED`) ou revogada (`REVOKED`), a interface não permite a continuidade do processo.

Após a validação inicial, a Web pode manter a referência da sessão apenas no contexto da sessão web (cookie seguro), evitando expor o identificador na URL durante as chamadas subsequentes.

A sessão temporária continua sendo controlada pela API no Redis, enquanto a Web mantém somente o contexto necessário para conduzir a interação.

**Resultado:** o usuário possui acesso à interface e pode iniciar o processo de autenticação.

### 2. Initialize Widget

Após validar a sessão, a interface precisa preparar os recursos necessários para inicializar o widget do provedor.

Essa etapa é iniciada pela própria Web através de uma solicitação ao BFF, que a encaminha à API.

A API é responsável por gerar as credenciais temporárias necessárias para inicializar o widget (no caso da Pluggy, o *Connect Token*).

O processo envolve:

- A Web solicita a inicialização do widget.
- O BFF encaminha a solicitação à API.
- A API valida novamente a `ConnectionSession` e recupera o `connectionId` associado.
- A API solicita ao provedor a geração do *Connect Token*, informando `clientUserId = connectionId` para vincular o futuro Item criado na Pluggy à `Connection` interna.
- O provedor disponibiliza o *Connect Token*.
- A API retorna o resultado à Web.
- A Web disponibiliza as informações necessárias para o JavaScript inicializar o widget.

As credenciais permanentes do provedor nunca são disponibilizadas ao navegador.

O *Connect Token* é uma credencial temporária destinada exclusivamente à inicialização do widget, não substituindo as credenciais utilizadas pelo backend para comunicação com o provedor.

**Resultado:** a interface possui os recursos necessários para inicializar o widget com a correlação `clientUserId = connectionId` configurada no provedor.

### 3. Provider Interaction

Com os recursos de inicialização disponíveis, a Web utiliza o módulo JavaScript correspondente ao provedor para carregar o widget.

Atualmente, a integração é realizada através do widget disponibilizado pela Pluggy.

Durante essa etapa:

- O módulo do provedor inicializa o widget.
- O usuário visualiza as instituições financeiras disponíveis.
- O usuário seleciona sua instituição financeira.
- O usuário realiza a autenticação e autorização junto à instituição.
- O provedor conduz o processo de conexão e cria o Item associado ao `clientUserId` (= `connectionId`).
- A interface acompanha os eventos disponibilizados pelo widget.

A integração específica do provedor permanece isolada em seu respectivo módulo JavaScript.

A lógica geral da interface não deve depender diretamente da implementação de um widget específico.

#### Widget Events

Os eventos disponibilizados pelo widget são utilizados para controlar a experiência do usuário e sincronizar o estado da sessão com a API:

| Event | Purpose |
|---|---|
| `onOpen` | Indica que o widget foi aberto. |
| `onClose` | Indica que o widget foi fechado pelo usuário; se fechado antes da conclusão, dispara o fluxo para marcar a `ConnectionSession` como `REVOKED`. |
| `onSuccess` | Indica que o widget concluiu a interação com sucesso; dispara a etapa 4 (`Submit Connection Details`) e a transição da `ConnectionSession` para `CONSUMED`. |
| `onError` | Comunica um erro durante a interação. |
| `onEvent` | Disponibiliza eventos adicionais do processo. |

Esses eventos permitem que a interface apresente mensagens, controle estados visuais e encaminhe informações necessárias à API.

Entretanto, os callbacks do widget não representam a confirmação definitiva da `Connection`.

O resultado final continua dependendo do processamento realizado pelo backend a partir da confirmação recebida através do webhook do provedor.

**Resultado:** o usuário conclui ou cancela a interação com o provedor e a interface reage ao evento correspondente.

### 4. Submit Connection Details

Após o widget emitir `onSuccess`, a interface encaminha as informações obtidas para a API através do BFF.

No caso da Pluggy, o callback fornece os dados do vínculo criado (como o identificador do Item e os dados do conector/instituição selecionada).

A API é responsável por:

- Validar novamente que a `ConnectionSession` está `ACTIVE` e não expirada.
- Identificar a `Connection` associada à sessão.
- Validar as informações recebidas e verificar a correspondência com a `Connection` (confirmando o provedor e a instituição financeira, bem como o `clientUserId = connectionId` quando aplicável).
- Persistir `ProviderId` e `FinancialInstitutionId` na `Connection` através da operação de domínio `SetProviderDetails(providerId, financialInstitutionId, updatedAt)`.
- Marcar a `ConnectionSession` como `CONSUMED`, impedindo reutilização ou reenvio posterior.

Essa atualização **não** ativa a `Connection` nem atribui `ExternalConnectionId` na entidade: o status permanece `PENDING` até que o backend receba a confirmação do provedor via webhook e execute `Activate(externalConnectionId, updatedAt)`.

**Resultado:** a `Connection` passa a possuir `ProviderId` e `FinancialInstitutionId` persistidos em `PENDING`, a `ConnectionSession` é marcada como `CONSUMED` e o fluxo aguarda o [Completion Flow](./completion-flow.md).

---

## BFF (Backend for Frontend)

A Web utiliza o padrão **Backend for Frontend (BFF)** para intermediar a comunicação entre o navegador e a API do OpenFinance.Adapter.

Essa abordagem evita que o navegador precise conhecer os endpoints internos e os detalhes de comunicação do backend.

O BFF disponibiliza endpoints próprios para a interface e utiliza um cliente HTTP para consumir a API.

### Responsibilities

O BFF é responsável por:

- Receber solicitações realizadas pelo JavaScript.
- Manter o contexto da `ConnectionSession`.
- Comunicar-se com a API.
- Encaminhar as informações necessárias.
- Adaptar as respostas da API para as necessidades da interface.

O BFF não deve reproduzir regras de negócio ou implementar operações que já pertencem à API.

### Service Communication

A comunicação entre Web e API é realizada através de HTTP.

Como ambas são aplicações independentes, a comunicação entre elas deverá possuir autenticação própria.

A utilização de uma API Key interna é uma possibilidade para identificar e autenticar a aplicação Web perante a API.

Essa credencial deve permanecer exclusivamente nas configurações do servidor e nunca ser disponibilizada ao navegador.

A implementação da autenticação entre serviços será tratada como uma etapa específica de segurança.

---

## Session Management

A `ConnectionSession` é criada durante o [Initiation Flow](./initiation-flow.md) e possui validade de 30 minutos.

A Web utiliza essa sessão para identificar e autorizar a participação do usuário no processo de conexão.

### Web Session

Após validar a `ConnectionSession`, a Web estabelece um contexto de sessão próprio para manter a referência necessária durante a interação.

Esse contexto pode ser mantido através de um cookie HTTP.

O cookie deve utilizar as propriedades de segurança apropriadas, incluindo:

- `HttpOnly`: impede o acesso ao cookie através de JavaScript.
- `Secure`: restringe seu envio a conexões HTTPS.
- `SameSite`: controla o envio do cookie em contextos entre diferentes sites.

A sessão web não substitui a `ConnectionSession` original.

Ela representa apenas o contexto utilizado pela interface para identificar o processo em andamento.

### Session Validation and Transitions

A validade e as transições de estado da `ConnectionSession` continuam sendo responsabilidade da API:

- **Validação contínua:** a Web não deve considerar uma sessão válida apenas porque ela foi validada no primeiro acesso (`/session/{sessionId}`). As operações relevantes devem continuar validando a sessão junto ao backend.
- **Consumo (`CONSUMED`):** ocorre ao concluir o fluxo de `onSuccess` na etapa 4 (`Submit Connection Details`), impedindo novo uso da sessão após o envio dos detalhes.
- **Revogação (`REVOKED`):** ocorre quando o usuário fecha/cancela o widget antes da conclusão (`onClose`) ou quando uma nova sessão é emitida para a mesma `Connection`.

Isso impede que sessões expiradas, consumidas ou revogadas continuem sendo utilizadas.

### Independence

A validade da `ConnectionSession` controla exclusivamente o acesso ao processo de autenticação através da interface web.

Ela não controla a confirmação do webhook ou a ativação da `Connection`.

Portanto, o processamento da conclusão deve continuar funcionando independentemente de a sessão estar `CONSUMED`, `REVOKED` ou expirada no momento em que o webhook chegar.

---

## Error Handling

A Web deve tratar os erros que podem ocorrer durante as diferentes etapas do processo.

Os principais cenários considerados são:

| Scenario | Expected Behavior |
|---|---|
| Invalid Session | Impedir o acesso à interface. |
| Expired Session | Informar que a sessão expirou. |
| Consumed or Revoked Session | Impedir a continuidade do processo e a reutilização da sessão. |
| Widget Initialization Failure | Informar que não foi possível iniciar a autenticação. |
| Provider Authentication Error | Apresentar uma mensagem apropriada ao usuário. |
| Widget Closed (`onClose`) | Revogar a sessão (`REVOKED`) quando fechada antes da conclusão e encerrar a interação sem ativar a `Connection`. |
| API Communication Failure | Informar que ocorreu um problema de comunicação. |
| Connection Submission Failure | Informar que não foi possível encaminhar as informações. |

Os erros apresentados ao usuário devem ser compreensíveis e não devem expor detalhes internos da aplicação ou credenciais dos provedores.

A Web também não deve interpretar uma falha de comunicação como uma confirmação de falha da `Connection`.

O estado definitivo deve ser consultado e determinado pelo backend.

---

## Connection Completion

A Web não possui autoridade para determinar a conclusão definitiva do processo.

Após encaminhar as informações necessárias na etapa 4, a interface pode apresentar um estado de processamento enquanto aguarda a confirmação do provedor.

A conclusão permanece sob responsabilidade da API através do webhook, conforme descrito em [Completion Flow](./completion-flow.md).

A interface pode apresentar uma mensagem de conclusão ao usuário após o `onSuccess`, mas não deve executar ou determinar a transição da `Connection` para `ACTIVE`.

---

## Security Considerations

A Web e a API são aplicações independentes e possuem responsabilidades de segurança distintas.

As principais considerações são:

- A `ConnectionSession` não deve ser exposta desnecessariamente.
- A comunicação entre navegador e Web deve utilizar HTTPS.
- A comunicação entre Web e API deve possuir autenticação própria.
- Credenciais permanentes dos provedores nunca devem ser disponibilizadas ao navegador.
- O *Connect Token* deve ser utilizado exclusivamente para inicialização do widget.
- Operações que alteram estado devem possuir proteção contra CSRF.
- A API deve validar a `ConnectionSession` nas operações relevantes.
- Informações sensíveis não devem ser expostas em logs ou mensagens de erro.

A segurança da comunicação entre serviços não substitui a validação das permissões e condições da `ConnectionSession`.

---

## Related Documentation

### Feature

- [Connection](./connection.md)
- [Initiation Flow](./initiation-flow.md)
- [Completion Flow](./completion-flow.md)

### Domain

- [Connection](../../domain/connection.md)
- [Connection Lifecycle](../../domain/connection-lifecycle.md)
- [Connection Rules](../../domain/connection-rules.md)
- [ConnectionSession](../../domain/connection-session.md)
- [ConnectionSession Lifecycle](../../domain/connection-session-lifecycle.md)
- [ConnectionSession Rules](../../domain/connection-session-rules.md)
