# ADR 0003: homologação e produção no mesmo cluster

- **Status:** Aceito (refinamento, 2026-12-25)

## Decisão

Um AKS só, com um namespace por ambiente (`autorepair-hom`, `autorepair-prod`). Os dois são publicados pelo mesmo pipeline: `develop` vai para homologação e `main` para produção (GitHub Environments `homologacao` e `producao`). O que separa os ambientes:

| Camada | Separação |
|---|---|
| Kubernetes | Namespace, Secrets e HPA próprios |
| Banco | Um banco Azure SQL por ambiente, com usuários próprios |
| Gateway | Caminhos `/hom/...` e `/prod/...` no mesmo API Management |
| Function | Uma Function App por ambiente |
| Segredos | Chaves do JWT e do webhook diferentes por ambiente, no Key Vault |
| Observabilidade | Serviço próprio no New Relic (`...-hom`, `...-prod`); alertas só em produção |

## Alternativas descartadas

- **Dois clusters:** dobraria o custo dominante (nós) e estouraria a cota de 6 vCPUs regionais.
- **Homologação efêmera (sobe no PR e é destruída):** exigiria provisionar AKS e banco a cada PR, em minutos, com um banco gratuito que pausa.

## Consequências

- Um pico em homologação compete por CPU com produção no mesmo nó. Para um projeto acadêmico, o requisito é existirem os dois ambientes com deploy automático, não isolamento de capacidade.
- `ResourceQuota` por namespace seria o próximo passo se a competição virasse problema.
