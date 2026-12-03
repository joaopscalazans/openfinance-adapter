# ConnectionSession Rules

Este documento descreve as regras de negócio e as invariantes que uma sessão temporária de conexão (`ConnectionSession`) deve respeitar, independentemente da infraestrutura utilizada.

## Ownership e Vínculo

- Toda `ConnectionSession` pertence exclusivamente ao usuário identificado em `UserId` e está vinculada a uma única `Connection` identificada em `ConnectionId`.
- Uma sessão não pode existir de forma órfã: `ConnectionId` e `UserId` são parâmetros obrigatórios e não vazios na criação da sessão.
- Uma sessão jamais pode ter sua titularidade transferida para outro usuário ou associada a outra conexão após ser criada.

## Opacidade e Segurança do Identificador

- O identificador da sessão (`Id`) é público na interface web (trafegado via URL ou query param), mas deve ser **opaco e aleatório**.
- O `Id` não deve conter, derivar ou revelar diretamente o `ConnectionId`, o `UserId` ou qualquer informação sensível de banco de dados.
- O `Id` deve ser gerado com entropia suficiente para impossibilitar ataques de enumeração, adivinhação ou colisão.

## Integridade do Ciclo de Vida e Uso Único

- Toda sessão recém-criada inicia obrigatoriamente no status `ACTIVE`.
- O acesso que gera o *Connect Token* (`POST /api/v1/connection-sessions/{sessionId}/access`) valida a sessão `ACTIVE` e a consome atomicamente; somente uma requisição recebe o token.
- Após o consumo, a sessão permanece no Redis até o TTL original de 30 minutos para que `/complete` e `onClose` recuperem sua associação com a `Connection`. Esse período não permite novo acesso ou geração de token.
- `onClose` não revoga uma sessão consumida. `REVOKED` aplica-se a uma sessão ainda `ACTIVE` invalidada ou substituída antes do consumo.
- Após transicionar para `CONSUMED` ou `REVOKED`, a sessão atinge um estado terminal:
  - Não pode retornar a `ACTIVE`.
  - Não pode alternar entre `CONSUMED` e `REVOKED`.
  - Não pode ser consumida novamente.
- Qualquer tentativa de transição proibida dispara exceção de domínio (`InvalidConnectionSessionTransitionException`).

## Regras de Tempo de Vida (TTL e Expiração)

- **Cálculo de Expiração:** Toda sessão possui um prazo de validade estrito de 30 minutos a partir de sua criação: `ExpiresAt = CreatedAt.AddMinutes(30)`.
- **Janela de Consumo:** Para ser consumida com sucesso durante `/access`, a sessão deve estar dentro do prazo de validade no instante da confirmação (`updatedAt < ExpiresAt`).
- **Bloqueio de Sessão Vencida:** Tentativas de consumir uma sessão com `updatedAt >= ExpiresAt` são rejeitadas pelo domínio com `SessionExpiredException`.

## Relação com o Redis

- As sessões são armazenadas na infraestrutura **exclusivamente no Redis**.
- O TTL de 30 minutos configurado na chave do Redis funciona como mecanismo operacional de limpeza automática de memória (garbage collection físico).
- O domínio é semanticamente desacoplado do Redis: a própria entidade `ConnectionSession` possui os atributos `ExpiresAt` e métodos de validação (`IsValid`), garantindo a integridade das regras mesmo que a chave ainda esteja presente no cache no milissegundo de expiração.

## Datas e Auditoria

- `CreatedAt` representa o instante UTC exato de criação da sessão e nunca deve ser alterado após persistido.
- `ExpiresAt` representa a data limite e permanece imutável.
- `UpdatedAt` representa a data/hora da última alteração de estado da sessão (`ACTIVE -> CONSUMED` ou `ACTIVE -> REVOKED`) e é atualizado a cada transição.
