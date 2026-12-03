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
| `PENDING` | `ACTIVE` | A conexão foi confirmada com sucesso pelo provedor e ativada. Exige `ProviderId` e `FinancialInstitutionId` já preenchidos na entidade e um `ExternalConnectionId` válido. |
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
- **Validação de invariantes:** A própria entidade `Connection` garante que a transição solicitada respeita o ciclo de vida e que as pré-condições de ativação sejam cumpridas. `Activate(externalConnectionId, updatedAt)` valida internamente se `ProviderId` e `FinancialInstitutionId` armazenados na entidade estão preenchidos e exige um `ExternalConnectionId` válido recebido como parâmetro.

## Domain methods

Cada transição de estado é exposta pela entidade `Connection` como um método explícito:

| Method | Allowed from | Description |
|---|---|---|
| `SetProviderDetails(...)` | `PENDING` | Preenche conjuntamente `ProviderId` e `FinancialInstitutionId`; não permite preencher apenas um. `InstitutionName` é informação complementar e não é obrigatória para `Activate(...)`; a operação deverá ser avaliada/atualizada para contemplar seu armazenamento. Mantém o status em `PENDING` e atualiza `UpdatedAt`. Após sair de `PENDING`, uma tentativa de preenchimento ou atualização lança `InvalidConnectionOperationException`. |
| `Activate(externalConnectionId, updatedAt)` | `PENDING`, `REQUIRES_REAUTHORIZATION` | Ativa a conexão. Recebe `ExternalConnectionId` e `UpdatedAt`; valida internamente que `ProviderId` e `FinancialInstitutionId` já armazenados na entidade (lançando `InvalidConnectionOperationException` caso ausentes), bem como o `ExternalConnectionId` recebido, estão preenchidos e válidos (não nulos nem vazios). |
| `RequireReauthorization(updatedAt)` | `ACTIVE` | Marca a conexão como pendente de nova autorização. |
| `Disconnect(updatedAt)` | `PENDING`, `ACTIVE`, `REQUIRES_REAUTHORIZATION` | Encerra a conexão permanentemente. |

Transições não permitidas disparam `InvalidConnectionTransitionException`.
