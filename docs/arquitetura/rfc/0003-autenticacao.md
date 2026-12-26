# RFC 0003: autenticação

- **Status:** Aceito em parte. O desenho geral e as decisões 1 a 3 são do usuário (2026-12-25/26). Os itens marcados como proposta são do assistente e aguardam revisão.

## Proposta

Dois tipos de usuário, dois caminhos, **um único formato de token**:

| Quem | Como entra | Onde |
|---|---|---|
| Funcionário (Admin, Atendente, Mecânico) | e-mail e senha | API (`POST /api/v1/auth/login`), com refresh token |
| Cliente | **só o CPF** | Function serverless (`POST /<env>/auth/cpf` no gateway) |

Os dois tokens são JWT HS256 com a mesma chave, issuer e audience. A API valida os dois e diferencia pelo claim `role`: `StaffOnly` (padrão e fallback) para funcionários, `CustomerOnly` para clientes. A `CustomerOnly` também confere se o cliente continua ativo.

Decisões do usuário (ticket 45):

1. CPF inexistente e cliente inativo respondem o mesmo 401, para não revelar quais CPFs têm cadastro.
2. Só CPF, sem segundo fator, como o enunciado pede. Quem souber o CPF de um cliente consegue o token dele (ver Riscos).
3. Token de 15 minutos, sem refresh token.

Propostas do assistente: CPF só com dígitos e mascarado nos logs; trigger com `AuthorizationLevel.Function`, para só o gateway chamar a function; usuário de banco da function só com `SELECT` em três colunas de `Customers`.

## Alternativas

- **Login do cliente dentro da API:** mais simples, mas o enunciado pede a function serverless.
- **Entra ID B2C / provedor externo:** resolveria senha e MFA, mas foge do "autenticar só com CPF" e acrescenta um serviço sem ganho na avaliação.
- **Chave assimétrica (RS256) emitida pela function:** separaria quem emite de quem valida. Exigiria publicar JWKS e trocar a validação da API. Com um emissor só, além da própria API, a chave simétrica no Key Vault basta.

## Riscos

- **Enumeração e uso de CPF alheio.** A mitigação planejada era limitar requisições por IP no gateway, mas o tier Consumption do API Management não tem `rate-limit-by-key` ([ADR 0005](../adr/0005-api-gateway.md)). As compensações propostas são um teto de 5 instâncias na function e um alerta para mais de 30 CPFs inexistentes em 5 minutos (ticket 53). **Decisão pendente do usuário.**
- Chave simétrica compartilhada: quem lê o Key Vault consegue emitir token. O acesso é por RBAC, só para as identidades da function, dos pipelines e de quem rodou o bootstrap.
