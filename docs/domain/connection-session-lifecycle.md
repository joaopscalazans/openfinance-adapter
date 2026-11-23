# ConnectionSession Lifecycle

Este documento descreve os estados possíveis de uma sessão temporária de conexão (`ConnectionSession`) e quais transições são permitidas durante seu ciclo de vida.

Uma `ConnectionSession` governa a autorização efêmera e segura para que um usuário conduza o processo de autenticação bancária associado a uma `Connection`.

## Status

| Status | Meaning |
|---|---|
| `ACTIVE` | A sessão foi criada, está dentro do prazo de validade (TTL de 30 minutos) e apta a ser utilizada na interface web para autenticação. |
| `CONSUMED` | A sessão foi utilizada com sucesso para autenticar e vincular a instituição financeira. Estado terminal. |
| `REVOKED` | A sessão foi explicitamente cancelada, substituída ou revogada por segurança antes de ser concluída. Estado terminal. |

---

## Allowed transitions

| Current status | Next status | Meaning |
|---|---|---|
| `ACTIVE` | `CONSUMED` | O usuário completou a autenticação com sucesso. Exige que a sessão não esteja expirada (`now < ExpiresAt`). |
| `ACTIVE` | `REVOKED` | A sessão ativa foi cancelada pelo usuário ou invalidada administrativamente/por segurança. |

Qualquer transição que não esteja listada acima é considerada inválida pelo domínio e dispara `InvalidConnectionSessionTransitionException`.

---

## Terminal states

Tanto `CONSUMED` quanto `REVOKED` são **estados terminais**:

- **Não reutilização:** Uma sessão em estado terminal não pode voltar para `ACTIVE` sob nenhuma condição.
- **Não interoperabilidade de encerramento:** Uma sessão consumida não pode ser revogada, e uma sessão revogada não pode ser consumida.
- **Novo processo exige nova sessão:** Caso o usuário precise recomeçar a autenticação, deve ser iniciada uma nova operação no caso de uso, gerando uma nova sessão.

---

## Transition diagram

```text
                 ┌──────────────┐
                 │    ACTIVE    │
                 └──────┬───────┘
                        │
            ┌───────────┴───────────┐
            │                       │
     now < ExpiresAt                │
            │                       │
     ┌──────▼───────┐        ┌──────▼───────┐
     │   CONSUMED   │        │   REVOKED    │
     └──────────────┘        └──────────────┘
      (Uso único ok)          (Cancelamento)
```

---

## Invariantes de Validade e Expiração

Além do status explícito, a `ConnectionSession` possui uma regra de validade temporal governada por `ExpiresAt`:

1. **Sessão Válida:** Uma sessão é considerada válida se, e somente se, estiver no estado `ACTIVE` e o horário atual for estritamente anterior à sua data de expiração (`now < ExpiresAt`).
2. **Tentativa de Consumir Sessão Expirada:** Caso seja invocado `Consume()` quando `now >= ExpiresAt`, a operação é rejeitada e dispara `SessionExpiredException`.
3. **Revogação de Sessão Expirada:** Uma sessão ativa expirada pode ser formalmente transicionada para `REVOKED` para fins de auditoria e encerramento de ciclo.

---

## Domain methods

Cada transição de estado é exposta pela entidade `ConnectionSession` como um método explícito:

| Method | Allowed from | Description |
|---|---|---|
| `Consume(DateTime updatedAt)` | `ACTIVE` | Marca a sessão como consumida. Exige `updatedAt < ExpiresAt`. Dispara `SessionExpiredException` se expirada ou `InvalidConnectionSessionTransitionException` se o status não for `ACTIVE`. |
| `Revoke(DateTime updatedAt)` | `ACTIVE` | Revoga a sessão permanentemente. Atualiza o status para `REVOKED` e registra `updatedAt`. |
| `IsValid(DateTime currentUtcTime)` | Qualquer | Retorna `true` se `Status == ConnectionStatus.Active` e `currentUtcTime < ExpiresAt`; caso contrário, retorna `false`. |

Transições não permitidas disparam `InvalidConnectionSessionTransitionException`.
