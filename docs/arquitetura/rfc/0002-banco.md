# RFC 0002: banco de dados

- **Status:** Aceito (usuário, 2026-12-25)

## Proposta

**Azure SQL Database, oferta gratuita, um banco por ambiente no mesmo servidor.** É o mesmo motor (SQL Server) do docker-compose, do k3d e dos testes de integração desde a Fase 1. O schema continua num único script idempotente (`db/init.sql`).

A justificativa completa, com o diagrama ER, os relacionamentos, a consistência (transações, concorrência otimista no estoque) e os índices, está em [banco-de-dados.md](../banco-de-dados.md) (ticket 47).

## Alternativas

- **PostgreSQL gerenciado:** obrigaria migrar o schema, o provider do EF Core e os testes, sem ganho funcional para o desafio.
- **SQL Server em container no cluster:** consome a memória de nós já pequenos, e backup e disponibilidade ficariam por conta do projeto.
- **Cosmos DB / NoSQL:** o domínio é relacional (OS com itens, estoque reservado, histórico com chave estrangeira para usuário) e depende de transação entre agregados no mesmo commit.

## Consequências

- O banco gratuito pausa quando ocioso: a primeira requisição depois da pausa leva até ~1 min. A API tem retry de conexão, a function usa retry configurável do SqlClient, e o Job do schema espera.
- Nenhuma probe periódica consulta o banco (só a startupProbe), e o uptime monitora `/health/live`. Assim o auto-pause continua funcionando e a cota mensal não se esgota.
