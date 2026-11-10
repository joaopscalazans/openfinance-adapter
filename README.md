# 📄  OpenFinanceAdapter (v0.1)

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
