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
* **Consolidação de Saldo:** Dados atualizados de saldo, moeda (BRL) e identificadores bancários em um formato simples e padronizado.

### 💸 3. Histórico de Transações (Extrato)
* **Consulta de Transações:** Extrato completo com valores (entradas e saídas), datas e descrições das movimentações.
* **Filtros e Paginação:** Suporte à busca por períodos específicos de data e navegação por páginas.
* **Categorização Básica:** Padronização dos tipos de pagamento (ex: PIX, Cartão, Transferência).

---

## 3. Resumo dos Capacidades da API (Endpoints Entregues)

| Funcionalidade | O que o cliente consegue fazer? |
| :--- | :--- |
| `POST /api/v1/connect/token` | Solicita permissão/token para abrir o widget de conexão do banco. |
| `POST /api/v1/connections` | Confirma e salva a conexão do banco finalizada pelo usuário. |
| `GET /api/v1/connections/{id}/accounts` | Lista todas as contas do usuário com seus respectivos saldos. |
| `GET /api/v1/accounts/{id}/transactions` | Busca o extrato de movimentações da conta com filtro por datas. |

---

#### A. Gerar Token de Conexão
* **Endpoint:** `POST /api/v1/connect/token`
* **Envio (Request):**
  ```json
  {
    "userId": "user_12345"
  }
  ```
* **Retorno (Response 200 OK):**
  ```json
  {
    "connectToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "expiresIn": 1800
  }
  ```

#### B. Registrar Conexão
* **Endpoint:** `POST /api/v1/connections`
* **Envio (Request):**
  ```json
  {
    "userId": "user_12345",
    "providerItemId": "item_98765"
  }
  ```
* **Retorno (Response 201 Created):**
  ```json
  {
    "connectionId": "conn_abc123",
    "status": "UPDATED",
    "createdAt": "2026-11-10T10:00:00Z"
  }
  ```

---

#### A. Listar Contas
* **Endpoint:** `GET /api/v1/connections/{connectionId}/accounts`
* **Retorno (Response 200 OK):**
  ```json
  {
    "connectionId": "conn_abc123",
    "accounts": [
      {
        "id": "acc_334455",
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

#### A. Listar Transações de uma Conta
* **Endpoint:** `GET /api/v1/accounts/{accountId}/transactions?fromDate=2026-11-01&toDate=2026-11-10&page=1`
* **Retorno (Response 200 OK):**
  ```json
  {
    "accountId": "acc_334455",
    "page": 1,
    "pageSize": 20,
    "total": 2,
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
    ]
  }
  ```

---
