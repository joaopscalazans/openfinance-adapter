# 📄  OpenFinanceAdapter 

> 🚧 **Status:** Em desenvolvimento

## Como rodar localmente

### Requisitos

- **Docker Desktop** (Windows/macOS) ou **Docker Engine** e Docker Compose v2 (Linux), para a execução recomendada.
- Para executar a API diretamente na máquina: **.NET SDK 10** e **Redis 7**.
- Credenciais da **Pluggy** para testar a integração com o provedor. O projeto pode ser iniciado sem credenciais, mas as chamadas que dependem da Pluggy não funcionarão.
- Git para clonar o repositório.

> Nesta branch, o projeto disponibiliza a API e o Redis. Não há interface Web nem PostgreSQL configurados no Compose.

### Opção 1: Docker Compose (recomendada)

1. Clone o repositório e entre na pasta:

   ```bash
   git clone https://github.com/joaopscalazans/openfinance-adapter.git
   cd openfinance-adapter
   ```

2. Crie seu arquivo de configuração local:

   ```bash
   cp .env.example .env
   ```

   Edite o `.env` e substitua os valores de exemplo pelas credenciais Pluggy. Confira se a URL está sem espaços extras ou aspas, por exemplo:

   ```dotenv
   Pluggy__ClientId=seu_client_id
   Pluggy__ClientSecret=seu_client_secret
   Pluggy__BaseUrl=https://api.pluggy.ai
   ```

   O `.env` contém credenciais: não compartilhe nem faça commit desse arquivo.

3. Construa a imagem e inicie a API e o Redis:

   ```bash
   docker compose up --build
   ```

4. A API fica disponível em <http://localhost:5000>. Em ambiente de desenvolvimento, a especificação OpenAPI fica em <http://localhost:5000/openapi/v1.json>.

Para encerrar os serviços, pressione `Ctrl+C` e execute `docker compose down`.

### Opção 2: executar com .NET CLI

1. Clone o repositório e entre na pasta, caso ainda não tenha feito isso. Inicie o Redis localmente na porta `6379`. Se preferir usar Docker apenas para o Redis, execute na raiz do projeto:

   ```bash
   docker compose up -d redis
   ```

2. No Linux ou macOS, configure as variáveis de ambiente no terminal. Use credenciais Pluggy válidas para testar a integração; sem elas, a aplicação pode iniciar, mas as chamadas ao provedor falharão.

   ```bash
   export ConnectionStrings__Redis=localhost:6379
   export Pluggy__ClientId=seu_client_id
   export Pluggy__ClientSecret=seu_client_secret
   export Pluggy__BaseUrl=https://api.pluggy.ai
   ```

   No PowerShell, use `$env:ConnectionStrings__Redis="localhost:6379"`, `$env:Pluggy__ClientId="seu_client_id"`, `$env:Pluggy__ClientSecret="seu_client_secret"` e `$env:Pluggy__BaseUrl="https://api.pluggy.ai"`.

3. Na raiz do projeto, restaure dependências e execute a API:

   ```bash
   dotnet run --project src/Api/Api.csproj --launch-profile http
   ```

   O perfil `http` disponibiliza a API em <http://localhost:5063>; a especificação OpenAPI fica em <http://localhost:5063/openapi/v1.json>.

Para parar a API, pressione `Ctrl+C`. Se iniciou o Redis pelo Compose, pare-o com `docker compose down`.

## 1. O que é o OpenFinanceAdapter?

O **OpenFinanceAdapter** é um serviço simplificado de integração financeira. Ele funciona como uma "ponte única" entre a aplicação e os provedores de Open Finance (inicialmente a **Pluggy**).

---

## 2. Funcionalidades

### 🔒 1. Gestão de Conexão (Autenticação do Usuário)
* **Geração de Token de Conexão:** Disponibilização de um endpoint que permite abrir a tela/widget de login do banco para o usuário final.
* **Registro de Conexão:** Mecanismo para vincular com segurança a conta bancária conectada ao usuário do sistema.

### 💳 2. Leitura de Contas e Saldos
* **Consulta Unificada de Contas:** Retorno detalhado das contas vinculadas (corrente, poupança ou investimentos).
* **Consulta de Saldo:** Dados retornados pela instituição, incluindo valor, moeda e identificadores da conta.

### 💸 3. Histórico de Transações (Extrato)
* **Consulta de Transações:** Movimentações com valores, datas e descrições fornecidas pela instituição.
* **Filtros e Paginação:** Filtro por período e continuação por cursor.
* **Categoria e Forma de Pagamento:** Incluídas quando fornecidas pela Pluggy.

## 3. Rotas da API

| Funcionalidade | O que o cliente consegue fazer? |
| :--- | :--- |
| `POST /api/v1/connections/init` | Cria uma conexão pendente e retorna o identificador e a URL da sessão. |
| `POST /api/v1/connection-sessions/{sessionId}/access` | Obtém o Connect Token para abrir o widget. |
| `POST /api/v1/connection-sessions/{sessionId}/complete` | Registra e ativa a conexão finalizada no widget. |
| `POST /api/v1/connection-sessions/{sessionId}/close` | Fecha a sessão de conexão. |
| `GET /api/v1/connections/{connectionId}/accounts` | Lista as contas e saldos de uma conexão ativa. |
| `GET /api/v1/accounts/{accountId}/transactions` | Consulta transações de uma conta com datas e cursor. |

### A. Iniciar uma conexão
* **Endpoint:** `POST /api/v1/connections/init`
* **Request:**
  ```json
  {
    "userId": "user_12345"
  }
  ```
* **Response (201 Created):**
  ```json
  {
    "connectionId": "7f936a3e-677f-4fb9-8528-27d7991c9a85",
    "redirectUrl": "https://app.example/session/SESSION_ID"
  }
  ```

### B. Acessar a sessão e obter o Connect Token
Abra a `redirectUrl` recebida na iniciação; o `sessionId` está no caminho `/session/{sessionId}`. A página de conexão chama a rota de acesso para obter o token.
* **Endpoint:** `POST /api/v1/connection-sessions/{sessionId}/access`
* **Request (opcional):**
  ```json
  {
    "oauthRedirectUri": "https://app.example/oauth/callback"
  }
  ```
* **Response (200 OK):**
  ```json
  {
    "connectToken": "eyJhbGciOiJIUzI1NiIs...",
    "expiresIn": 1800,
    "includeSandbox": false
  }
  ```

### C. Completar ou fechar a sessão
Após o widget concluir a conexão, a aplicação cliente envia os dados do Item Pluggy:
* **Endpoint:** `POST /api/v1/connection-sessions/{sessionId}/complete`
* **Request:**
  ```json
  {
    "provider": "pluggy",
    "institutionId": "42",
    "institutionName": "Itaú",
    "externalId": "ITEM_ID_DA_PLUGGY"
  }
  ```
* **Response (200 OK):**
  ```json
  {
    "status": "ACTIVE",
    "message": "Connection activated successfully."
  }
  ```

Após acessar a sessão, se a interação for encerrada sem completar o vínculo, use `POST /api/v1/connection-sessions/{sessionId}/close`. Se a conexão ainda estiver pendente, ela será marcada como desconectada; a resposta é `204 No Content`.

### D. Listar contas
* **Endpoint:** `GET /api/v1/connections/{connectionId}/accounts`
* **Identificador:** `connectionId` é o UUID retornado pela rota de iniciação.
* **Retorno (Response 200 OK):**
  ```json
  {
    "connectionId": "7f936a3e-677f-4fb9-8528-27d7991c9a85",
    "accounts": [
      {
        "id": "a658c848-e475-457b-8565-d1fffba127c4",
        "name": "Conta Corrente Principal",
        "type": "BANK",
        "subtype": "CHECKING_ACCOUNT",
        "balance": 2500.75,
        "currencyCode": "BRL",
        "accountNumber": "12345-6",
        "bankName": "Itaú"
      }
    ]
  }
  ```

---

### E. Listar transações de uma conta
* **Endpoint:** `GET /api/v1/accounts/{accountId}/transactions?fromDate=2026-11-01&toDate=2026-11-10`
* **Identificador:** `accountId` é o UUID da conta retornado em `accounts[].id`.
* **Datas:** `fromDate` e `toDate` são opcionais e inclusivas.
* **Paginação:** Omita `cursor` na primeira chamada. Nas seguintes, envie `nextCursor` como parâmetro de query `cursor` (URL-encoded); `nextCursor` será `null` quando não houver mais resultados.
* **Retorno (Response 200 OK):**
  ```json
  {
    "accountId": "a658c848-e475-457b-8565-d1fffba127c4",
    "items": [
      {
        "id": "tx_001",
        "description": "Pagamento Supermercado",
        "amount": -154.30,
        "currencyCode": "BRL",
        "date": "2026-11-09T14:30:00Z",
        "paymentMethod": "PIX",
        "category": "Alimentação"
      },
      {
        "id": "tx_002",
        "description": "Transferência Recebida",
        "amount": 500.00,
        "currencyCode": "BRL",
        "date": "2026-11-08T09:15:00Z",
        "paymentMethod": "TED",
        "category": "Transferências"
      }
    ],
    "nextCursor": "opaque-cursor"
  }
  ```

---
