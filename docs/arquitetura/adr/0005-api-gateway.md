# ADR 0005: API Gateway

- **Status:** Aceito em parte. O API Management Consumption e a validação de JWT no gateway foram decididos no refinamento (2026-12-25). O resto é proposta do assistente, e a falta de limite por IP é **decisão pendente do usuário**.

## Decisão

- **API Management, tier Consumption**, uma instância para os dois ambientes, separados por caminho:
  - `/<env>/api/...` → Traefik no AKS (com o `Host` do ambiente) → API;
  - `/<env>/auth/...` → Function App, com a chave da function, que só o gateway conhece;
  - `/<env>/health/live` → probe de liveness da API, para o monitor de uptime.
- **JWT validado no gateway quando a requisição traz um** (assinatura, issuer, audience). Rotas sem token (login de funcionário, consulta pública da OS, webhook) passam, e a API, que conhece as rotas, decide o que exige autenticação. A API valida sempre (defesa em profundidade).

## Alternativas descartadas

- **Kong no cluster (plano B do refinamento):** tem limite por IP, mas põe o login da function atrás do AKS e consome memória dos nós.
- **Gateway só roteando, sem validar JWT:** descartado no refinamento.
- **Exigir JWT em tudo no gateway:** quebraria as rotas públicas. A alternativa seria listar no gateway as rotas protegidas, duplicando a autorização da API.

## Pontos em aberto

1. **Sem `rate-limit-by-key` no tier Consumption.** O limite por IP no login por CPF ([RFC 0003](../rfc/0003-autenticacao.md)) não é possível. A política `rate-limit` só conta por subscription key, e o login é anônimo. Proposta do assistente: alerta de CPFs inexistentes + teto de instâncias da function, com o risco registrado. As outras opções são Kong (acima) e o tier Developer, de custo fixo mensal.
2. **Backend em HTTP para o IP público do ingress.** O IP aceita chamadas diretas, que pulam a validação do gateway, mas não a da API. O tier Consumption não entra em VNet.
