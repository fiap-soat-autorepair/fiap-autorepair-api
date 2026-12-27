# ADR 0004: ferramenta de observabilidade

- **Status:** Aceito (refinamento, 2026-12-25: OpenTelemetry + New Relic). O desenho das métricas, a exportação condicional e os alertas são propostas do assistente (tickets 46 e 53).

## Decisão

- **Instrumentação: OpenTelemetry** na API e na function, exportando por **OTLP**. As aplicações não conhecem o fornecedor: o destino vem das variáveis `OTEL_EXPORTER_OTLP_*`.
- **Backend: New Relic, plano gratuito**, com:
  - traces;
  - logs JSON correlacionados pelo trace id;
  - métricas de negócio (OS abertas, tempo por status, falhas de integração, logins por resultado);
  - o agente do cluster (CPU e memória de nós e pods).
- **Dashboards, alertas e uptime como código** (provider `newrelic` do Terraform, repo `infra-k8s`).

## Alternativas descartadas

- **Agente .NET do New Relic:** menos código, mas prende a aplicação ao fornecedor.
- **Datadog:** trial de 14 dias, que acaba antes da entrega.
- **Azure Monitor / Application Insights:** nativo da nuvem, mas o enunciado cita Datadog e New Relic, e a cobrança de ingestão de logs pesa no crédito de estudante.
- **Dashboards criados na interface e exportados em JSON:** se perdem ao recriar a conta, e não passam por revisão em PR.

## Consequências

- Sem as variáveis do New Relic, tudo roda igual e nada é exportado. Localmente, um OpenTelemetry Collector no compose (`--profile observability`) mostra a telemetria no console.
- O `CorrelationId` no corpo das requisições continua, somado ao trace id W3C, que cobre também as rotas GET.
