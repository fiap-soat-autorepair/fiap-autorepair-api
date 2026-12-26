# Arquitetura (Fase 3)

Documentação arquitetural dos quatro repositórios do AutoRepair. Mora aqui, no repo da API, por decisão do refinamento (ticket 54); os outros repos apontam para cá.

| Documento | Conteúdo |
|---|---|
| [Diagramas](diagramas.md) | Componentes (nuvem, APIs, banco, monitoramento) e sequências do login por CPF e da vida de uma OS |
| [Banco de dados](banco-de-dados.md) | Justificativa do Azure SQL, diagrama ER, relacionamentos, índices (ticket 47) |
| [RFC 0001: nuvem](rfc/0001-nuvem.md) | Por que Azure |
| [RFC 0002: banco](rfc/0002-banco.md) | Por que Azure SQL (resumo; o detalhe está em "Banco de dados") |
| [RFC 0003: autenticação](rfc/0003-autenticacao.md) | CPF numa function serverless, JWT compartilhado com a API |
| [ADR 0001: comunicação](adr/0001-comunicacao.md) | HTTP síncrono pelo gateway, eventos de domínio em processo |
| [ADR 0002: escala](adr/0002-escala.md) | HPA nos pods + autoscaler de nós |
| [ADR 0003: ambientes](adr/0003-ambientes-no-mesmo-cluster.md) | Homologação e produção no mesmo AKS |
| [ADR 0004: observabilidade](adr/0004-observabilidade.md) | OpenTelemetry + New Relic |
| [ADR 0005: gateway](adr/0005-api-gateway.md) | API Management Consumption |
| [ADR 0006: acesso dos pipelines à Azure](adr/0006-acesso-dos-pipelines.md) | OIDC com identidade gerenciada |

## Status

- **Aceito**: decidido pelo usuário, no refinamento (2026-12-25) ou numa discussão depois.
- **Proposto**: sugestão do assistente, implementada na sessão autônoma de 2026-12-26 e **ainda não revisada pelo usuário**.

Cada documento diz quem decidiu e o que foi descartado. Essa é a regra do [`CLAUDE.md`](../../CLAUDE.md), seção 2.

## Repositórios

| Repo | O que tem |
|---|---|
| [`fiap-autorepair-api`](https://github.com/fiap-soat-autorepair/fiap-autorepair-api) | A API (.NET 10, Clean Architecture), manifestos Kubernetes, schema do banco, esta documentação |
| [`fiap-autorepair-auth-function`](https://github.com/fiap-soat-autorepair/fiap-autorepair-auth-function) | Function de login por CPF e o Terraform da Function App |
| [`fiap-autorepair-infra-k8s`](https://github.com/fiap-soat-autorepair/fiap-autorepair-infra-k8s) | Bootstrap da Azure, AKS, API Management, dashboards e alertas |
| [`fiap-autorepair-infra-database`](https://github.com/fiap-soat-autorepair/fiap-autorepair-infra-database) | Azure SQL (servidor, bancos, usuários) |
