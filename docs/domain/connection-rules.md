# Connection Rules

Este documento descreve as regras de negócio e as invariantes que uma conexão deve respeitar, independentemente do provedor ou da tecnologia utilizada.

## Ownership

- Toda conexão deve estar associada a um usuário.
- Toda conexão deve estar associada a um provedor.
- A conexão pertence ao usuário identificado em `UserId`.
- Operações sobre uma conexão devem respeitar a propriedade dessa conexão.

## Provider independence

- O domínio reconhece que uma conexão está associada a um provedor.
- O domínio não precisa conhecer a identidade concreta, o nome ou os detalhes de implementação desse provedor.
- Particularidades de cada provedor não devem determinar as regras gerais da entidade `Connection`.

## Identity

- Toda conexão possui um identificador interno.
- O identificador externo representa a conexão no sistema do provedor e deve ser tratado como opaco pelo domínio.
- O identificador interno e o identificador externo possuem finalidades diferentes e não devem ser confundidos.

## Status integrity

- Toda conexão deve possuir um status válido.
- Uma conexão recém-criada inicia em `PENDING`.
- Uma conexão `DISCONNECTED` não pode voltar a um estado ativo.
- Uma mudança de status só pode ocorrer por uma transição permitida no documento `connection-lifecycle.md`.
- A entidade deve proteger suas próprias invariantes; não deve ser possível alterar seu status livremente por atribuição externa.
- Transições inválidas lançam `InvalidConnectionTransitionException`.

## ExternalConnectionId

- `ExternalConnectionId` é `null` quando a conexão é criada em `PENDING`.
- A presença de um `ExternalConnectionId` válido (não nulo, não vazio) é uma pré-condição obrigatória para ativar a conexão. Essa regra é aplicada pelo domínio no método `Activate()`.
- Após a ativação, `ExternalConnectionId` passa a identificar a conexão no sistema do provedor e deve ser tratado como opaco pelo domínio.

## Dates

- `CreatedAt` representa o momento de criação da conexão e não deve ser alterado durante seu ciclo de vida.
- `UpdatedAt` representa a última atualização persistida da conexão e deve ser atualizado quando houver uma alteração relevante nos seus dados.
- `UpdatedAt` é atualizado automaticamente pela entidade em cada transição de estado.

## Open decisions

- Se deve existir alguma restrição de unicidade envolvendo `ProviderId` e `ExternalConnectionId`. Essa regra depende das garantias oferecidas pelo provedor e da política do produto.
