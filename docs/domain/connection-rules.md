# Connection Rules

Este documento descreve as regras de negócio e as invariantes que uma conexão deve respeitar, independentemente do provedor ou da tecnologia utilizada.

## Ownership e Vínculo

- Toda conexão representa o vínculo direto de um **usuário** com uma **instituição financeira**.
- A conexão pertence ao usuário identificado em `UserId` perante a instituição financeira em `FinancialInstitutionId`.
- O provedor externo de Open Finance não é o proprietário da conexão; ele atua exclusivamente como intermediário técnico de comunicação e obtenção dos dados.
- Operações sobre uma conexão devem respeitar a titularidade e o contexto de segurança do usuário.

## Intermediação e Independência de Provedor

- O domínio reconhece que o vínculo com a instituição financeira foi estabelecido por meio de um provedor específico (`ProviderId`).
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

## ExternalConnectionId

- `ExternalConnectionId` pode ser `null` quando a conexão for criada no estado inicial `PENDING`.
- A presença de um `ExternalConnectionId` válido (não nulo e não vazio) é uma pré-condição obrigatória para ativar a conexão (`Activate()`).
- Após a ativação, `ExternalConnectionId` serve de chave de correlação nas operações de consulta de contas, saldos e movimentações intermediadas pelo provedor.

## Datas e Auditoria

- `CreatedAt` representa o momento de criação da conexão e nunca deve ser alterado após persistido.
- `UpdatedAt` representa a data/hora da última alteração de estado ou atributo da conexão e deve ser atualizado automaticamente em cada transição de ciclo de vida.

## Decisões em Aberto

- Definição de regras de unicidade: avaliar política de negócio para permitir ou restringir múltiplas conexões ativas do mesmo usuário para uma mesma instituição financeira através do mesmo provedor.
