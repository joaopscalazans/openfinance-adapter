# 📄  OpenFinanceAdapter 

> 🚧 **Status:** Em desenvolvimento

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
