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
- Solicitar à API o acesso à sessão e a geração do *Connect Token*, operação que valida e consome a sessão atomicamente.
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
4. **Submit Connection Details:** encaminha as informações obtidas para a API usando a sessão já consumida em `/access`.

Essas etapas dão continuidade ao processo iniciado em [Initiation Flow](./initiation-flow.md).

### 1. Access Interface

O processo começa quando a aplicação principal redireciona o usuário para a URL disponibilizada durante a inicialização da `Connection`.

A URL contém o identificador opaco da `ConnectionSession`.

**Endpoint:**

```http
GET /session/{sessionId}
```

A rota recebe o identificador opaco para iniciar a interface. A autorização efetiva para inicializar o widget ocorre na chamada de acesso descrita na etapa seguinte. Ao preparar a página, a Web:

- Recebe o identificador da sessão.
- Estabelece o contexto necessário para as próximas interações.
- Disponibiliza a página de conexão.

Se a sessão for inválida, expirada, consumida (`CONSUMED`) ou revogada (`REVOKED`), a API rejeita a solicitação de acesso ao widget e a interface não permite a continuidade do processo.

Após a validação inicial, a Web pode manter a referência da sessão apenas no contexto da sessão web (cookie seguro), evitando expor o identificador na URL durante as chamadas subsequentes.

A sessão temporária continua sendo controlada pela API no Redis, enquanto a Web mantém somente o contexto necessário para conduzir a interação.

**Resultado:** o usuário possui acesso à página e pode solicitar a inicialização do widget; isso, por si só, não valida nem consome a sessão.

### 2. Initialize Widget

Após validar a sessão, a interface precisa preparar os recursos necessários para inicializar o widget do provedor.

Essa etapa é iniciada pela própria Web através de uma solicitação ao BFF, que a encaminha à API.

A API é responsável por gerar as credenciais temporárias necessárias para inicializar o widget (no caso da Pluggy, o *Connect Token*).

O acesso ao widget e a geração do token são uma única operação de API:

- A Web solicita a inicialização do widget.
- O BFF encaminha a solicitação à API.
- A API recebe `POST /api/v1/connection-sessions/{sessionId}/access`, valida que a `ConnectionSession` está `ACTIVE` e não expirada, e recupera o `connectionId` associado.
- A API solicita ao provedor a geração do *Connect Token*, informando `clientUserId = connectionId` para vincular o futuro Item criado na Pluggy à `Connection` interna.
- Após a geração bem-sucedida, a API consome a sessão atomicamente (`ACTIVE` → `CONSUMED`); somente a requisição que conseguir consumi-la recebe o token. Se a geração falhar, a sessão permanece `ACTIVE`.
- A sessão consumida permanece no Redis até o TTL original de 30 minutos, sem renovação, para permitir a associação com a `Connection` em `/complete` e no encerramento via `onClose`.
- O provedor disponibiliza o *Connect Token*.
- A API retorna o resultado à Web.
- A Web disponibiliza as informações necessárias para o JavaScript inicializar o widget.

As credenciais permanentes do provedor nunca são disponibilizadas ao navegador.

O *Connect Token* é uma credencial temporária destinada exclusivamente à inicialização do widget, não substituindo as credenciais utilizadas pelo backend para comunicação com o provedor.

**Resultado:** a interface possui os recursos necessários para inicializar o widget com a correlação `clientUserId = connectionId`; a sessão foi consumida atomicamente no acesso.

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
| `onClose` | Indica que o widget foi fechado pelo usuário; se fechado antes da conclusão, a `ConnectionSession` permanece `CONSUMED` e a API transiciona a `Connection` de `PENDING` para `DISCONNECTED`. |
| `onSuccess` | Indica que o widget concluiu a interação com sucesso; dispara a etapa 4 (`Submit Connection Details`) enviando `provider`, `institutionId` e `institutionName` (sem `itemId`) para `/complete`. |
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

- Recuperar a `ConnectionSession` pelo `sessionId` (armazenada no Redis até seu TTL original de 30 minutos após o consumo em `/access`).
- Utilizar a associação da sessão para localizar a `Connection` correspondente.
- Registrar os detalhes recebidos (`provider`, `institutionId`, `institutionName`, sem `itemId`) mantendo o status da `Connection` em `PENDING`, sem depender do recebimento prévio do webhook. `InstitutionName` é complementar e não é exigido por `Activate(...)`.
- Garantir idempotência na submissão repetida com os mesmos dados (`200 OK`) e rejeitar dados divergentes (`409 Conflict`).

Essa atualização **não** ativa a `Connection` nem atribui `ExternalConnectionId` na entidade: o status permanece `PENDING` até que o backend receba a confirmação do provedor via webhook e execute `Activate(externalConnectionId, updatedAt)`.

**Resultado:** os detalhes do provedor e da instituição são registrados com a `Connection` em `PENDING`; a `ConnectionSession` já estava `CONSUMED` desde `/access`, e o fluxo aguarda o [Completion Flow](./completion-flow.md).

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

Na v1, não haverá autenticação adicional entre Web e API. O `sessionId` opaco, de uso único e validado/consumido pela API em `/access`, constitui a autorização inicial para essa operação. O navegador não recebe credenciais de comunicação entre serviços.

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

- **Consumo atômico (`CONSUMED`):** ocorre na geração do *Connect Token* (`POST /api/v1/connection-sessions/{sessionId}/access`), impedindo que outra requisição obtenha o token. A sessão consumida permanece no Redis até seu TTL original de 30 minutos para permitir a associação com a `Connection` nas etapas seguintes.
- **Encerramento (`onClose`):** quando o usuário fecha o widget antes da conclusão, a `ConnectionSession` permanece `CONSUMED` e a API transiciona a `Connection` de `PENDING` para `DISCONNECTED`. Se o navegador for fechado abruptamente, a `Connection` permanece `PENDING`.
- **Revogação (`REVOKED`):** ocorre quando uma sessão ativa é invalidada/substituída antes de ser consumida.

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
| Widget Closed (`onClose`) | Manter a sessão como `CONSUMED` e transicionar a `Connection` de `PENDING` para `DISCONNECTED`, sem ativá-la. |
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
- Na v1, não há credencial adicional de autenticação entre Web e API; o `sessionId` opaco de uso único autoriza inicialmente o acesso ao fluxo.
- Credenciais permanentes dos provedores nunca devem ser disponibilizadas ao navegador.
- O *Connect Token* deve ser utilizado exclusivamente para inicialização do widget.
- Operações que alteram estado devem possuir proteção contra CSRF.
- A API deve validar a `ConnectionSession` nas operações relevantes.
- Informações sensíveis não devem ser expostas em logs ou mensagens de erro.

A segurança da comunicação entre serviços não substitui a validação das permissões e condições da `ConnectionSession`.

---

## Related Documentation

### Feature

- [Connection](./overview.md)
- [Initiation Flow](./initiation-flow.md)
- [Completion Flow](./completion-flow.md)

### Domain

- [Connection](../../domain/connection.md)
- [Connection Lifecycle](../../domain/connection-lifecycle.md)
- [Connection Rules](../../domain/connection-rules.md)
- [ConnectionSession](../../domain/connection-session.md)
- [ConnectionSession Lifecycle](../../domain/connection-session-lifecycle.md)
- [ConnectionSession Rules](../../domain/connection-session-rules.md)
