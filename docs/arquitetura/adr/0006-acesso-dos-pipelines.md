# ADR 0006: acesso dos pipelines à Azure

- **Status:** Proposto (assistente, 2026-12-26). Muda o que o backlog do ticket 48 descrevia (App Registration).

## Decisão

- **OIDC do GitHub Actions com uma identidade gerenciada** (`id-autorepair-github`), criada pelo bootstrap (`fiap-autorepair-infra-k8s/bootstrap`). Nenhuma senha da Azure é guardada no GitHub: o client id, o tenant e a assinatura são variáveis da organização, não segredos.
- **Credencial federada por GitHub Environment** (`homologacao`, `producao`), mais `pull_request` para `plan`. A regra de aprovação de um environment vale também para o acesso à Azure.
- **Papéis:**
  - `Contributor` na assinatura;
  - `Role Based Access Control Administrator` com condição: só pode atribuir `Key Vault Secrets User` e `Storage Blob Data Owner`, o que a Function App precisa;
  - acesso de dados ao estado do Terraform e ao Key Vault.
- **Segredos das aplicações no Key Vault**, gerados pelo Terraform e lidos no deploy (API) ou por Key Vault reference (function).

## Alternativas descartadas

- **App Registration com service principal:** o caminho mais documentado, mas depende de permissão no diretório do Entra ID (às vezes bloqueada em contas de estudante) e deixa um objeto no tenant depois que a assinatura acaba.
- **Client secret em segredo do GitHub:** expira, precisa de rotação e vaza se impresso num log.
- **`User Access Administrator`:** deixaria a identidade se promover a Owner.
