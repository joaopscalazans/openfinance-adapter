# Connection Rules

Este documento descreve as regras de negócio e as invariantes que uma conexão deve respeitar, independentemente do provedor ou da tecnologia utilizada.

## Ownership e Vínculo

- Toda conexão representa o vínculo direto de um **usuário** com uma **instituição financeira**.
- A conexão pertence ao usuário identificado em `UserId` perante a instituição financeira em `FinancialInstitutionId`.
- O provedor externo de Open Finance não é o proprietário da conexão; ele atua exclusivamente como intermediário técnico de comunicação e obtenção dos dados.
- Operações sobre uma conexão devem respeitar a titularidade e o contexto de segurança do usuário.

## Intermediação e Independência de Provedor

- O domínio reconhece que o vínculo com a instituição financeira é estabelecido por meio de um provedor específico (`ProviderId`), cuja definição é associada durante o ciclo de vida da conexão, antes da ativação.
- O domínio não precisa conhecer a identidade concreta, o nome ou os detalhes de implementação de um provedor específico.
- Particularidades operacionais ou limitações técnicas de cada provedor não devem contaminar as regras gerais da entidade `Connection`.

## Identidade e Distinções

- **Identificador Interno (`Id`):** Identificador exclusivo da conexão na aplicação.
- **Identificador do Usuário (`UserId`):** Identifica o titular e proprietário da conexão.
- **Identificador da Instituição Financeira (`FinancialInstitutionId`):** Identifica a entidade bancária/financeira com a qual o usuário estabeleceu o vínculo.
- **Identificador do Provedor (`ProviderId`):** Identifica o serviço parceiro utilizado para intermediar o acesso Open Finance.
- **Identificador Externo (`ExternalConnectionId`):** Representa o identificador do vínculo no sistema do provedor (ex.: *Item ID*). Deve ser tratado como opaco pelo domínio da aplicação.

Cada um desses identificadores possui semântica e finalidades distintas e nunca devem ser confundidos.

## Integridade do Status e Ciclo de Vida

- Toda conexão deve possuir um status válido.
- Uma conexão recém-criada inicia em `PENDING`.
- Uma conexão `DISCONNECTED` é terminal e não pode voltar a nenhum estado ativo.
- Uma mudança de status só pode ocorrer por meio de uma transição explicitamente permitida no documento `connection-lifecycle.md`.
- A entidade deve proteger suas próprias invariantes; não deve ser possível alterar seu status livremente por atribuição externa ou direta.
- Transições inválidas disparam exceção de domínio (`InvalidConnectionTransitionException`).

## Identificadores na Criação, Preenchimento e Ativação

- **Na criação (`PENDING`):** `ProviderId`, `ExternalConnectionId` e `FinancialInstitutionId` são nulos no momento da criação.
- **No preenchimento (`PENDING`):** `SetProviderDetails(...)` recebe e preenche conjuntamente `ProviderId` e `FinancialInstitutionId`; não é permitido preencher apenas um deles. `InstitutionName` é informação complementar, pode ser armazenada e não é obrigatória para `Activate(...)`. A operação, a persistência, a Application e os testes deverão ser avaliados/atualizados para contemplar esse dado; sua assinatura final permanece pendente dessa atualização. A operação não altera o status da conexão, atualiza `UpdatedAt` e pode ser repetida enquanto a conexão permanecer `PENDING`. Após a conexão sair de `PENDING`, novas tentativas lançam `InvalidConnectionOperationException`.
- **Na ativação (`ACTIVE`):** `Activate(externalConnectionId, updatedAt)` recebe `ExternalConnectionId` e `UpdatedAt`. Antes de ativar, valida internamente se `ProviderId` e `FinancialInstitutionId`, já armazenados nos atributos da entidade, estão preenchidos e válidos (não nulos nem vazios), lançando `InvalidConnectionOperationException` caso não estejam, além de validar o `ExternalConnectionId` recebido.
- A tentativa de ativar uma conexão sem que os três identificadores estejam presentes e válidos dispara exceção e impede a mudança de status.
- Após a ativação, os três identificadores são preservados para assegurar a rastreabilidade do vínculo.

## Datas e Auditoria

- `CreatedAt` representa o momento de criação da conexão e nunca deve ser alterado após persistido.
- `UpdatedAt` representa a data/hora da última alteração de estado ou atributo da conexão e deve ser atualizado em cada transição de ciclo de vida e em cada preenchimento bem-sucedido de `ProviderId` e `FinancialInstitutionId`.

## Decisões em Aberto

- Definição de regras de unicidade: avaliar política de negócio para permitir ou restringir múltiplas conexões ativas do mesmo usuário para uma mesma instituição financeira através do mesmo provedor.
