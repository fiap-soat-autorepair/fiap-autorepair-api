# ADR 0001: padrão de comunicação

- **Status:** Aceito (desenho das Fases 1 e 2, mantido na Fase 3)

## Decisão

- **Entre clientes e sistema: HTTP síncrono (REST), sempre pelo API Management.** A API é uma Minimal API versionada (`/api/v1`); a function expõe uma rota só.
- **Dentro da API: eventos de domínio em processo.** O agregado `ServiceOrder` registra `ServiceOrderStatusChangedEvent`, e um dispatcher o entrega aos handlers **depois** do commit: o e-mail de status e a métrica de tempo por status. Falha no handler não desfaz a transição; ela é logada e contada como falha de integração.
- **Integração de entrada assíncrona por natureza (decisão do orçamento): webhook HTTP idempotente**, autenticado por `X-Api-Key`. Repetir a mesma decisão responde 200 sem efeito.
- **Function → banco direto (só leitura)**, sem passar pela API.

## Alternativas descartadas

- **Mensageria (Service Bus, RabbitMQ):** daria entrega garantida ao e-mail. Seria um serviço a mais para provisionar, pagar e monitorar, para um único consumidor que tolera perda (o histórico da OS continua correto). Fica como evolução, se surgir um segundo consumidor ou uma exigência de entrega garantida.
- **Function chamando a API para validar o cliente:** acoplaria o login à disponibilidade da API e exigiria um endpoint interno novo. A leitura direta de três colunas, com usuário próprio, é mais simples e mais restrita.
- **Outbox transacional para os eventos:** resolveria "commit feito, e-mail perdido". É over-engineering para notificação de status (ver `CLAUDE.md`, seção 3).
