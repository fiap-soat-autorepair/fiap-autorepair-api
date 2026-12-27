# Backlog — Fase 3 (Tech Challenge)

> Criado em 2026-12-25. Enunciado: `13SOAT - Fase 3 - Tech Challenge.pdf` (raiz). Continua a numeração do backlog da Fase 2 (tickets 32-42).
>
> Estratégia: o que é código (API, function, observabilidade) é construído e validado **localmente** primeiro (docker-compose, k3d, Functions Core Tools). A Azure só é provisionada quando os repositórios de infraestrutura estiverem prontos, e fica ligada apenas para integrar, ensaiar e gravar. Crédito em 2026-12-25: R$ 583,12.

## Índice

| # | Feature | Repo | Depende de | Status |
|---|---|---|---|---|
| 43 | Reorganização do repo da API e fluxo de branches | api | — | ✅ concluído |
| 44 | Login por CPF — mudanças na API | api | — | ✅ concluído |
| 45 | Function de autenticação por CPF | auth-function | 44 | 🔶 código pronto; Terraform depois do 48 |
| 46 | Observabilidade no código (logs JSON, traces, métricas de negócio) | api, auth-function | 45 | ⏳ |
| 47 | Modelagem do banco — ajustes, diagrama ER e justificativa | api | 44 | ✅ concluído (revisar desvio nos índices) |
| 48 | Bootstrap da Azure (providers, estado do Terraform, OIDC) | infra-k8s | — | ⏳ |
| 49 | Terraform do banco gerenciado + pipeline | infra-database | 48 | ⏳ |
| 50 | Terraform do cluster AKS + pipeline | infra-k8s | 48 | ⏳ |
| 51 | API Gateway | infra-k8s | 50 | ⏳ |
| 52 | Deploy contínuo da API e da function (homologação e produção) | api, auth-function | 49, 50, 51 | ⏳ |
| 53 | Dashboards, alertas e uptime | infra-k8s | 46, 52 | ⏳ |
| 54 | Documentação arquitetural e READMEs dos 4 repos | todos | 43-53 | ⏳ |
| 55 | Entrega — vídeo, PDF, avaliadores | — | 54 | ⏳ |

## Decisões já fechadas

- **Nuvem: Azure** (Azure for Students, `brazilsouth`). Cota da região: 6 vCPUs no total, 4 por família de VM. Providers de AKS, API Management, Functions e Storage precisam ser registrados antes do primeiro `apply` (ticket 48).
- **Cluster: AKS no tier Free**, de 1 a 2 nós de 2 vCPUs (autoscaler de nós + HPA). Substitui a VM com k3s da Fase 2, que não escalava nós.
- **Banco: Azure SQL free**, um banco para homologação e outro para produção (a oferta permite até 10 por assinatura).
- **Function: Azure Functions Flex Consumption**, em .NET.
- **Gateway: API Management Consumption.** Plano B, se o tier não estiver disponível em `brazilsouth`: Kong no cluster.
- **Observabilidade: New Relic** (plano gratuito). Datadog descartado pelo trial de 14 dias.
- **Organização no GitHub `fiap-soat-autorepair`**, com 4 repositórios públicos: `fiap-autorepair-api` (este, transferido e renomeado de `fiap-postgraduated-workshop`), `fiap-autorepair-auth-function`, `fiap-autorepair-infra-k8s` e `fiap-autorepair-infra-database`. O namespace do código continua `Fiap.Workshop.*`: renomear mexeria em todos os arquivos, no Docker, no K8s e no CI, sem ganho para a entrega. "Workshop" foi descartado no nome dos repositórios por soar como curso/seminário em inglês.
- **Ambientes:** `develop` → homologação e `main` → produção, nos 4 repos (GitHub Environments `homologacao` e `producao`, já criados). Homologação e produção ficam **no mesmo AKS, em namespaces separados**: dois clusters dobrariam o custo e estourariam a cota de vCPUs. Nos repos de Terraform, a `develop` roda `plan` e a `main` roda `apply`. Essa leitura do enunciado vai num ADR.
- **Já configurado na organização:** rulesets de proteção (`main` e `develop` só por PR) nos 4 repos, time `avaliadores` com leitura e convite ao `soat-architecture` (pendente de aceite), Actions podendo criar PRs e aprovação obrigatória para PRs de colaboradores externos.
- **Decisões por ticket (2026-12-25):** o usuário aceitou as propostas do assistente para os tickets 45 a 54, sem alterar nenhuma; as alternativas descartadas ficam registradas em cada ticket. O ticket 44 foi discutido à parte em 2026-12-26 (decisões no próprio ticket).

## Ticket 43: Reorganização do repo da API e fluxo de branches

**Descrição:** adaptar o repo da API ao modelo de 4 repositórios e ao fluxo `develop` → homologação / `main` → produção.

- `main` passa a ser a branch padrão e de produção; a `release` é aposentada (alinhar o conteúdo da `main` com o da `release` antes)
- Remover `infra/` (o Terraform vai para os repos de infraestrutura, tickets 49/50) e o overlay `k8s/overlays/azure` (substituído no ticket 52)
- Imagem no GHCR da organização (`ghcr.io/fiap-soat-autorepair/fiap-autorepair-api`)
- CI em PR para `develop` e `main` (build, testes unitários e de integração); o deploy fica para o ticket 52
- Reimportar o projeto no SonarCloud dentro da organização (feito pelo usuário) e atualizar `SONAR_TOKEN`
- Limpar os segredos e a variável da Fase 2 (`SQL_*`, `JWT_SECRET_KEY`, `WEBHOOK_API_KEY`, `DEPLOY_ENABLED`)
- Exigir os checks do CI no ruleset
- Atualizar a descrição do repositório (ainda menciona "Phase 1")

**Resultado (2026-12-26):** PRs #94 e #95 mesclados; `main` é a branch padrão; a `release` foi apagada e o snapshot da Fase 2 ficou na branch `entrega-fase-2/api`; o ruleset exige `CI / Build`, `CI / Unit Tests` e `CI / Integration Tests`; só o `SONAR_TOKEN` restou nos segredos; a imagem no GHCR da organização é pública. Pendente do lado do usuário: reimportar o projeto no SonarCloud (até lá, o job do Sonar falha na `main`).

## Ticket 44: Login por CPF — mudanças na API

**Descrição:** preparar a API para aceitar o token emitido pela function e definir o que esse token protege.

**Decidido (2026-12-26):**
1. **Status do cliente:** `Customer.IsActive` (padrão `true`), alterado **só** pelas rotas `POST /customers/{id}/activation` e `POST /customers/{id}/deactivation` (Attendant/Admin). O `PUT /customers/{id}` não mexe no status. O assistente tinha recomendado seguir `Service`/`InventoryItem`, que trocam `IsActive` pelo `PUT`. O usuário decidiu por rotas próprias: desativar um cliente bloqueia o login dele, e o fluxo precisa de tratamento de segurança próprio.
2. **O token do cliente** serve para ele consultar as próprias OS e aprovar ou recusar o orçamento. A aprovação reaproveita o `ProcessBudgetDecisionUseCase`, com checagem de que a OS é do cliente do token, e fica registrada no usuário de sistema, como no webhook. Rejeitado: autor polimórfico no histórico (`ChangedByCustomerId`), porque registraria o mesmo fato de dois jeitos enquanto o webhook continuar gravando `System`.
3. **Funcionários** continuam com e-mail e senha na API; o CPF vale só para o cliente.
4. **Autorização:** uma policy de funcionário vira a padrão de toda rota autenticada, e as rotas do cliente exigem uma policy própria (role `Customer` + claim `customer_id`). Assim uma rota nova já nasce fechada para o token do cliente.

5. **Consulta anônima** (`GET /service-orders/lookup`, CPF/CNPJ + placa) convive com as rotas autenticadas do cliente (decisão do usuário na etapa 3).
6. **Cliente ativo** é conferido a cada requisição pela policy `CustomerOnly` (decisão do usuário na etapa 3), e não em cada use case.

**Etapas:** (1) status do cliente; (2) policies e fechamento das rotas sem policy; (3) consulta das próprias OS; (4) decisão de orçamento pelo cliente; (5) README, CONTEXT e backlog.

**Resultado (2026-12-26):** rotas `POST /customers/{id}/activation` e `/deactivation`; policies `StaffOnly` (padrão e fallback) e `CustomerOnly` (com checagem de cliente ativo no banco); `GET /me/service-orders`, `GET /me/service-orders/{id}` e `POST /me/service-orders/{id}/budget-decision`; primeiros testes funcionais do projeto. Contrato do token para o ticket 45: mesma chave, issuer e audience da API, claims `sub`, `customer_id` e `role: "Customer"` (detalhes no `CONTEXT.md`, §6 «Login por CPF»).

## Ticket 45: Function de autenticação por CPF

**Descrição:** repo `fiap-autorepair-auth-function`. `POST /auth/cpf` com `{ cpf }`: valida os dígitos do CPF, consulta o cliente no banco, confere se está ativo e devolve um JWT aceito pela API.

- Retry na conexão com o banco (o Azure SQL free demora até ~1 min para acordar do auto-pause)
- Login no banco com usuário próprio, só com leitura na tabela `Customers`
- Testes unitários; roda local com Functions Core Tools contra o SQL do docker-compose
- Resposta igual para CPF inexistente e cliente inativo? (mesma preocupação da consulta pública, que não vaza existência de cadastro)

**Decidido:**
- **Terraform da Function App no próprio repo da function** (o deploy cria a infra e publica o código). Descartado: colocá-lo no repo `infra-k8s`, que é do cluster.
- **Chave do JWT compartilhada pelo Azure Key Vault**, lida pela function e pelo pipeline da API. Descartado: segredo da organização no GitHub copiado à mão a cada `apply` (passo manual que quebra o deploy automático).

**Decidido pelo usuário no início da implementação (2026-12-26):**
1. **Mesma resposta (401) para CPF inexistente e para cliente inativo.** Descartado: 404/403, que deixaria descobrir quais CPFs têm cadastro.
2. **Só CPF, sem senha nem segundo fator**, como pede o enunciado. Risco conhecido: quem souber o CPF de um cliente consegue o token dele. Mitigação: limite de requisições por IP no gateway (ticket 51) e ADR (ticket 54).
3. **Token de 15 minutos, sem refresh token.**

**Propostas pelo assistente na implementação** (registradas no README da function):
4. CPF só com 11 dígitos, sem pontuação, como o campo `document` da API.
5. CPF mascarado nos logs (`***25`).
6. `correlationId` no corpo, como nas rotas de escrita da API, e o mesmo padrão de código (Clean Architecture, `Output`, FluentValidation). Sem EF Core: uma query parametrizada com `Microsoft.Data.SqlClient` e retry configurável com os limites do `EnableRetryOnFailure` da API.
7. **Trigger com `AuthorizationLevel.Function`**: só o gateway, que tem a chave da function, chama a Function App. Com `Anonymous`, a URL direta da Function App escaparia do limite de requisições do gateway (a mitigação da decisão 2). Consequência para o ticket 51: o Terraform da function grava a chave no Key Vault e o do gateway lê de lá.
8. Testes de integração contra o `db/init.sql` **da API**, baixado pelo CI da branch equivalente, e não contra uma cópia do schema.

**Etapas:** (1) scaffold e CI; (2) `POST /api/v1/auth/cpf`; (3) testes de integração; (4) Terraform da Function App, login próprio no banco e Key Vault, depois do ticket 48.

**Resultado parcial (2026-12-26):** etapas 1 a 3 mescladas na `develop` da function (PR #1). 44 testes unitários e 8 de integração; checks obrigatórios `CI / Build`, `CI / Unit Tests` e `CI / Integration Tests`. Validado de ponta a ponta com `func start` contra o SQL do docker-compose: o token emitido pela function é aceito pela API em `/api/v1/me/service-orders` e recusado (403) nas rotas de funcionário.

## Ticket 46: Observabilidade no código

**Descrição:** o que o enunciado pede que dependa da aplicação, não da plataforma.

- **Logs em JSON** (hoje o Serilog escreve texto puro no console)
- **Correlação entre requisições:** hoje o `CorrelationId` vem no corpo da requisição, informado pelo cliente, e as rotas GET não têm nenhum. Proposta: trace id do W3C (`traceparent`) propagado do gateway até a API e gravado em todo log
- **Métricas de negócio:** OS criada (volume diário); transição de status com o tempo gasto no status anterior (tempo médio por status — o histórico já tem tudo o que é preciso); falhas de integração (e-mail, webhook, function)
- Mesma coisa na function: logs JSON e trace

**Decidido:** instrumentação com **OpenTelemetry**, exportando para o New Relic por OTLP: trocar de ferramenta não exige mexer no código. Descartado: agente .NET do New Relic (menos código, mas preso ao fornecedor).

**Resultado (2026-12-26, sessão autônoma; as decisões abaixo são propostas do assistente, ainda não revisadas pelo usuário):**

- **API**: logs JSON com trace id (`@tr`/`@sp`); traces HTTP de entrada e saída e SQL; métricas `workshop.service_orders.opened`, `workshop.service_orders.status.duration` (por `status`/`next_status`) e `workshop.integrations.failures` (`email`, `budget_webhook`). Export OTLP só com `OTEL_EXPORTER_OTLP_ENDPOINT` definido; coletor local no profile `observability` do compose. Detalhes e alternativas descartadas no CONTEXT, §6 «Observabilidade».
- **Function**: traces da invocação e do SQL, logs por OTLP, métrica `auth.customer.authentications` por `result`. Só o worker exporta (o host não, para não duplicar logs). Ver o README da function, decisões 8 e 9.
- **`CorrelationId` no corpo continua.** O trace id W3C foi somado, não trocado: remover o campo quebraria o contrato das rotas de escrita.
- **"Falhas de integração (function)"**: a falha de autenticação virou a métrica da própria function. A falha de *chamar* a function (5xx, timeout) fica com as métricas do API Gateway (ticket 51).

## Ticket 47: Modelagem do banco

**Descrição:** o enunciado pede "melhorar e documentar a modelagem do banco de dados, garantindo consistência e performance" e uma justificativa formal da escolha do banco, com diagrama ER.

- Diagrama ER e explicação dos relacionamentos
- Justificativa da escolha (Azure SQL / SQL Server)
- `Customers.IsActive` (se aprovado no ticket 44)

**Decidido — ajustes com caminho real de uso:**
- Índice em `ServiceOrderStatusHistories (ServiceOrderId, ChangedAt)` e em `ServiceOrders (CreatedAt)`, para as consultas de tempo por status e volume diário
- Controle de concorrência (`rowversion`) em `InventoryItems`: duas OS reservando a mesma peça ao mesmo tempo podem passar do estoque. Mesmo problema já registrado para `RefreshTokens` (`CONTEXT.md` §9 item 14)
- **Descartado por agora:** migrar os horários para UTC. O sistema grava `DateTime.Now` no fuso de Brasília; com a expansão para várias unidades, UTC seria o mais correto, mas mexe no sistema inteiro

**Resultado (2026-12-26, sessão autônoma — revisar):** `InventoryItems.RowVersion` com concorrência otimista (o repositório devolve ao `UPDATE` o valor lido no `GetByIdAsync`); índice em `ServiceOrders (Status)` para a listagem de funcionários; validator do orçamento rejeitando a mesma peça repetida (bug encontrado no caminho); documento [`docs/arquitetura/banco-de-dados.md`](arquitetura/banco-de-dados.md) com justificativa, diagrama ER, relacionamentos, consistência e índices. **Desvio:** os dois índices decididos acima (`ServiceOrderStatusHistories (ServiceOrderId, ChangedAt)` e `ServiceOrders (CreatedAt)`) não foram criados, porque nenhuma consulta os usaria: o histórico já vem com a OS e as métricas saem do OpenTelemetry (ticket 46). Detalhes no `CONTEXT.md`, §5 «Modelagem do banco».

## Ticket 48: Bootstrap da Azure

**Descrição:** o que precisa existir antes de qualquer pipeline de Terraform rodar.

- Registrar os providers (`ContainerService`, `ApiManagement`, `Web`, `Storage`, `OperationalInsights`, `ManagedIdentity`)
- Storage Account para o estado remoto do Terraform
- App registration com credenciais federadas (OIDC) para os 4 repos × 2 ambientes, sem senha guardada no GitHub
- Variáveis da organização: `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, `AZURE_SUBSCRIPTION_ID`
- Script versionado e documentado (é o único passo feito à mão, porque é ele que cria o que os pipelines usam)

**Resultado (2026-12-26, sessão autônoma; código pronto, não executado):** `bootstrap/bootstrap.sh` no repo `fiap-autorepair-infra-k8s` (PR #1). **Desvio:** identidade gerenciada com credenciais federadas no lugar de App Registration (ADR 0006), proposta do assistente aguardando revisão. O script também cria o Key Vault compartilhado e as variáveis `SHARED_RESOURCE_GROUP`, `TFSTATE_STORAGE_ACCOUNT` e `KEY_VAULT_NAME`.

## Ticket 49: Terraform do banco gerenciado

**Descrição:** repo `fiap-autorepair-infra-database`. Servidor Azure SQL, bancos free de homologação e produção, regra de firewall para serviços da Azure, senhas geradas pelo Terraform. Pipeline: `fmt`/`validate`/`plan` na `develop` e em PRs, `apply` na `main`.

O schema (`db/init.sql`) continua no repo da API: este repo cria o servidor e os bancos; a API aplica o schema no deploy (ticket 52).

**Resultado (2026-12-26, sessão autônoma; não aplicado):** repo `fiap-autorepair-infra-database`, PR #1. Os bancos se chamam `autorepair_hom` e `autorepair_prod`, com sublinhado, porque o `init.sql` faz `USE` sem colchetes. Usuários de aplicação com o mínimo de permissão (`autorepair_api` sem DDL; `autorepair_auth` só com `SELECT` em três colunas, concedido pelo `init.sql`). Connection strings no Key Vault.

## Ticket 50: Terraform do cluster AKS

**Descrição:** repo `fiap-autorepair-infra-k8s`. AKS no tier Free com autoscaler de nós (1 a 2), ingress controller e agente do New Relic no cluster (CPU e memória dos nós e dos pods). Mesmo modelo de pipeline do ticket 49.

**Resultado (2026-12-26, sessão autônoma; não aplicado):** repo `fiap-autorepair-infra-k8s`, PR #2. **Desvio:** Traefik em vez de um ingress-nginx, que foi aposentado em 2026; o Traefik é o mesmo do k3d. Chaves do JWT e do webhook geradas aqui, por ambiente, no Key Vault.

## Ticket 51: API Gateway

**Descrição:** API Management Consumption na frente de tudo: `/auth` → function, `/api` → ingress do AKS, separado por ambiente.

**Decidido:** o gateway também valida o JWT antes de repassar (defesa em profundidade); a API continua validando. Descartado: o gateway só rotear e deixar a validação inteira para a API.

**Resultado (2026-12-26, sessão autônoma; não aplicado):** repo `fiap-autorepair-infra-k8s`, PR #3. A rota `/<env>/auth` é criada pelo repo da function, para evitar dependência circular de `apply`. **Pendente do usuário:** o tier Consumption não tem `rate-limit-by-key`, então o limite por IP do login por CPF não é possível. A recomendação do assistente está no ADR 0005.

## Ticket 52: Deploy contínuo da API e da function

**Descrição:** `develop` → namespace de homologação, `main` → namespace de produção (overlays Kustomize por ambiente). Function App de homologação e de produção. Smoke test pelo gateway depois de cada deploy.

**Decidido:** o schema é aplicado por um Job no cluster, como o overlay local já faz (o firewall do Azure SQL libera os serviços da Azure). Descartado: `sqlcmd` no runner do GitHub, abrindo uma regra temporária de firewall para o IP dele.

**Resultado (2026-12-26, sessão autônoma; código pronto, não executado):** overlays `k8s/overlays/hom` e `prod` sobre um componente `k8s/components/azure`, e `deploy.yml` reutilizável chamado pelo CI da `develop` e da `main`. A sequência é: Secrets a partir do Key Vault, Job do schema, rollout e smoke test pelo gateway. A function tem o próprio deploy no repo dela (`cd.yml`, com Terraform). Detalhes no CONTEXT, §7 «Deploy contínuo na Azure».

## Ticket 53: Dashboards, alertas e uptime

**Descrição:**
- Dashboards: volume diário de OS, tempo médio por status (Diagnóstico, Execução, Finalização), erros e falhas nas integrações, latência das APIs, CPU e memória do Kubernetes
- Alertas: falhas no processamento de OS (o que conta como falha precisa ser definido)
- Uptime: monitor sintético em `/health/live` (nunca `/health/ready`, que consulta o banco, impede o auto-pause e gasta a cota grátis)

**Decidido:** dashboards e alertas como código (provider `newrelic` do Terraform, no repo `infra-k8s`). Descartado: criá-los na interface e exportar em JSON.

**Resultado (2026-12-26, sessão autônoma; não aplicado):** `observability/` no repo `fiap-autorepair-infra-k8s`, PR #4, com estado e pipeline próprios. Um dashboard por ambiente, alertas de produção e monitor ping em `/prod/health/live` pelo gateway. "Falha no processamento de OS" foi definida como 5xx nas rotas de OS, falha de integração ou indisponibilidade. Pendente: credenciais do New Relic e e-mail de alerta, como variáveis da organização.

## Ticket 54: Documentação arquitetural e READMEs

- Diagrama de componentes (nuvem, APIs, banco, monitoramento)
- Diagramas de sequência: autenticação por CPF e abertura de OS
- RFCs: escolha da nuvem, do banco, da estratégia de autenticação
- ADRs: padrão de comunicação, HPA + autoscaler, homologação/produção no mesmo cluster, ferramenta de observabilidade, gateway
- README de cada repo: propósito, tecnologias, execução e deploy, diagrama daquele repo, link do Swagger
- **Decidido:** RFCs e ADRs em `docs/arquitetura/` no repo da API, com link nos outros READMEs. Descartado: repositório ou wiki separados

**Resultado parcial (2026-12-26, sessão autônoma):** `docs/arquitetura/` com diagrama de componentes, sequências (login por CPF, vida de uma OS), RFCs 0001-0003 e ADRs 0001-0006, cada um com status (aceito pelo usuário ou proposto pelo assistente). A justificativa do banco com o diagrama ER fica em `banco-de-dados.md` (ticket 47, PR #99). Falta: README de cada repo com diagrama próprio e link do Swagger, revisão final depois que os PRs forem mesclados.

## Ticket 55: Entrega

- Vídeo de **até 15 min** (o da Fase 2 teve 15:46): autenticação com CPF, pipeline rodando, deploy automático, consumo das APIs protegidas, dashboard com análise ao vivo, logs e traces
- PDF do portal: links dos 4 repos, do vídeo e da documentação, confirmação do `soat-architecture` nos 4 repos
- `terraform destroy` depois da gravação
