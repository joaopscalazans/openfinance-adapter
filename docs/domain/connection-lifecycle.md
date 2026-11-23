# Connection Lifecycle

Este documento descreve os estados possíveis de uma conexão e quais transições são permitidas durante seu ciclo de vida.

Uma `Connection` gerencia a validade e a usabilidade do vínculo entre um usuário e uma instituição financeira, intermediado por um provedor externo de Open Finance.

## Status

| Status | Meaning |
|---|---|
| `PENDING` | A conexão foi iniciada pelo usuário, mas ainda não foi confirmada ou ativada junto ao provedor. Pode não ter ainda a instituição financeira confirmada. |
| `ACTIVE` | A conexão foi estabelecida com sucesso, possuindo instituição financeira e identificador externo confirmados. Enquanto ativa, permite consultas subsequentes sem necessidade de reautenticação pelo usuário. |
| `REQUIRES_REAUTHORIZATION` | A conexão foi interrompida ou expirou permissões (ex.: consentimento vencido, alteração de credenciais bancárias ou MFA requerido) e precisa de nova autorização para voltar a ser utilizada. |
| `DISCONNECTED` | A conexão com a instituição financeira foi encerrada permanentemente e não pode ser reativada. |

## Allowed transitions

| Current status | Next status | Meaning |
|---|---|---|
| `PENDING` | `ACTIVE` | A conexão foi confirmada com sucesso pelo provedor e ativada. Exige `ProviderId`, `ExternalConnectionId` e `FinancialInstitutionId`. |
| `PENDING` | `DISCONNECTED` | A conexão pendente foi cancelada pelo usuário ou descartada pelo provedor. |
| `ACTIVE` | `REQUIRES_REAUTHORIZATION` | A conexão passou a exigir uma nova autorização/consentimento do usuário. |
| `ACTIVE` | `DISCONNECTED` | A conexão foi revogada ou encerrada (pelo usuário ou pela instituição). |
| `REQUIRES_REAUTHORIZATION` | `ACTIVE` | A reautorização foi concluída com sucesso e a conexão voltou a operar. |
| `REQUIRES_REAUTHORIZATION` | `DISCONNECTED` | A conexão em pendência de reautorização foi encerrada permanentemente. |

Qualquer transição que não esteja listada acima é considerada inválida pelo domínio.

## Terminal state

`DISCONNECTED` é um estado terminal:

- Uma conexão desconectada não pode ser reativada sob nenhuma circunstância.
- Caso o usuário deseje restabelecer o acesso à mesma instituição financeira, deverá ser criado um novo registro de `Connection`.
- O registro anterior permanece desconectado, preservando integridade e histórico de auditoria.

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

O domínio define quais transições são válidas, sem se acoplar aos mecanismos técnicos que sinalizam tais eventos:

- **Webhooks do provedor:** A infraestrutura pode receber notificações de eventos (ex.: conexão concluída, falha de login, consentimento expirado).
- **Ações da aplicação:** A camada de aplicação coordena os fluxos de caso de uso e invoca as transições na entidade `Connection`.
- **Validação de invariantes:** A própria entidade `Connection` garante que a transição solicitada respeita o ciclo de vida e que pré-condições (presença conjunta de `ProviderId`, `ExternalConnectionId` e `FinancialInstitutionId` para ativação) sejam cumpridas.

## Domain methods

Cada transição de estado é exposta pela entidade `Connection` como um método explícito:

| Method | Allowed from | Description |
|---|---|---|
| `Activate(providerId, externalConnectionId, financialInstitutionId, updatedAt)` | `PENDING`, `REQUIRES_REAUTHORIZATION` | Ativa a conexão. Exige `ProviderId`, `ExternalConnectionId` e `FinancialInstitutionId` válidos (não nulos e não vazios). |
| `RequireReauthorization(updatedAt)` | `ACTIVE` | Marca a conexão como pendente de nova autorização. |
| `Disconnect(updatedAt)` | `PENDING`, `ACTIVE`, `REQUIRES_REAUTHORIZATION` | Encerra a conexão permanentemente. |

Transições não permitidas disparam `InvalidConnectionTransitionException`.
