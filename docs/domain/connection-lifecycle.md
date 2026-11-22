# Connection Lifecycle

Este documento descreve os estados possíveis de uma conexão e quais transições são permitidas durante seu ciclo de vida.

## Status

| Status | Meaning |
|---|---|
| `PENDING` | A conexão foi iniciada, mas ainda não foi confirmada como ativa. |
| `ACTIVE` | A conexão foi estabelecida e está disponível para uso. |
| `REQUIRES_REAUTHORIZATION` | A conexão precisa de uma nova autorização para voltar a ser utilizada normalmente. |
| `DISCONNECTED` | A conexão foi encerrada e não pode ser reativada. |

## Allowed transitions

| Current status | Next status | Meaning |
|---|---|---|
| `PENDING` | `ACTIVE` | A conexão foi confirmada. |
| `PENDING` | `DISCONNECTED` | A conexão pendente foi cancelada ou encerrada. |
| `ACTIVE` | `REQUIRES_REAUTHORIZATION` | A conexão passou a exigir nova autorização. |
| `ACTIVE` | `DISCONNECTED` | A conexão foi encerrada. |
| `REQUIRES_REAUTHORIZATION` | `ACTIVE` | A nova autorização foi concluída e confirmada. |
| `REQUIRES_REAUTHORIZATION` | `DISCONNECTED` | A conexão foi encerrada. |

Qualquer transição que não esteja listada acima é inválida.

## Terminal state

`DISCONNECTED` é um estado terminal.

- Uma conexão desconectada não pode ser reativada.
- Se o usuário quiser estabelecer uma nova conexão, deverá ser criado um novo registro de `Connection`.
- O registro anterior permanece desconectado, preservando seu histórico.

## Transition diagram

```text
                 ┌──────────────┐
                 │   PENDING    │
                 └──────┬───────┘
                        │
                 ┌──────▼───────┐
                 │    ACTIVE    │◄──────────────┐
                 └───┬──────┬───┘               │
                     │      │                   │
                     │      ▼                   │
                     │  ┌────────────────────┐  │
                     │  │ REQUIRES           │  │
                     │  │ REAUTHORIZATION    │──┘
                     │  └─────────┬──────────┘
                     │            │
                     ▼            ▼
                 ┌──────────────────┐
                 │   DISCONNECTED   │
                 └──────────────────┘
```

## Who causes a transition?

O domínio define quais transições são válidas, mas não precisa conhecer o mecanismo que informa que uma transição deve ocorrer.

Por exemplo:

- A infraestrutura pode receber e interpretar um webhook.
- A camada de aplicação coordena o caso de uso e solicita a mudança.
- A entidade `Connection` valida se a transição solicitada é permitida.

O domínio não deve depender de webhooks, HTTP ou de um provedor específico.

## Domain methods

Cada transição de estado é exposta pela entidade `Connection` como um método explícito:

| Method | Allowed from | Description |
|---|---|---|
| `Activate(externalConnectionId, updatedAt)` | `PENDING`, `REQUIRES_REAUTHORIZATION` | Ativa a conexão. Exige `ExternalConnectionId` não vazio. |
| `RequireReauthorization(updatedAt)` | `ACTIVE` | Marca a conexão como pendente de nova autorização. |
| `Disconnect(updatedAt)` | `PENDING`, `ACTIVE`, `REQUIRES_REAUTHORIZATION` | Encerra a conexão permanentemente. |

Transições não listadas lançam `InvalidConnectionTransitionException`.

## Open decisions

- Definir quais acontecimentos externos podem motivar cada transição. Essa definição deve permanecer independente do mecanismo técnico usado para detectá-los.
