# Diagramas

## Componentes

```mermaid
flowchart LR
    cliente([Cliente])
    staff([Atendente / Mecânico / Admin])
    parceiro([Sistema externo do orçamento])

    subgraph azure[Azure - brazilsouth]
        apim[API Management<br/>Consumption]

        subgraph func[Function App - Flex Consumption]
            auth[Login por CPF<br/>POST /auth/cpf]
        end

        subgraph aks[AKS - tier Free, 1 a 2 nós]
            traefik[Traefik<br/>ingress]
            subgraph hom[namespace autorepair-hom]
                apihom[API .NET 10<br/>HPA]
                mailhom[Mailpit]
            end
            subgraph prod[namespace autorepair-prod]
                apiprod[API .NET 10<br/>HPA]
                mailprod[Mailpit]
            end
            nri[Agente New Relic]
        end

        subgraph sql[Azure SQL - servidor único]
            dbhom[(autorepair_hom)]
            dbprod[(autorepair_prod)]
        end

        kv[Key Vault<br/>segredos e connection strings]
    end

    nr[New Relic<br/>traces, logs, métricas,<br/>dashboards, alertas, uptime]

    cliente -->|HTTPS| apim
    staff -->|HTTPS| apim
    parceiro -->|HTTPS + X-Api-Key| apim
    apim -->|/env/auth| auth
    apim -->|/env/api, /env/health| traefik
    traefik --> apihom
    traefik --> apiprod
    auth -->|SELECT 3 colunas| dbhom
    auth --> dbprod
    apihom --> dbhom
    apiprod --> dbprod
    apihom --> mailhom
    apiprod --> mailprod
    kv -.->|Key Vault references| auth
    kv -.->|Secrets no deploy| aks
    apihom -.->|OTLP| nr
    apiprod -.->|OTLP| nr
    auth -.->|OTLP| nr
    nri -.-> nr
    nr -.->|ping /prod/health/live| apim
```

O gateway valida o JWT quando há um ([ADR 0005](adr/0005-api-gateway.md)). A API sempre valida.

## Login por CPF

```mermaid
sequenceDiagram
    autonumber
    actor C as Cliente
    participant G as API Management
    participant F as Function (login por CPF)
    participant DB as Azure SQL
    participant A as API

    C->>G: POST /prod/auth/cpf {correlationId, cpf}
    G->>F: POST /api/v1/auth/cpf + x-functions-key
    F->>F: valida formato e dígitos do CPF
    alt CPF inválido
        F-->>C: 400 com errorMessages
    end
    F->>DB: SELECT Id, Document, IsActive FROM Customers WHERE Document = @cpf
    alt não existe ou inativo
        F-->>C: 401 (mesma resposta nos dois casos)
    else ativo
        F->>F: JWT de 15 min (sub, customer_id, role=Customer)
        F-->>C: 200 {accessToken}
    end
    C->>G: GET /prod/api/v1/me/service-orders + Bearer
    G->>G: validate-jwt (chave, issuer, audience)
    G->>A: GET /api/v1/me/service-orders
    A->>A: policy CustomerOnly (role + cliente ainda ativo)
    A->>DB: OS do customer_id do token
    A-->>C: 200 com as OS do cliente
```

## Vida de uma OS (abertura até a decisão do orçamento)

```mermaid
sequenceDiagram
    autonumber
    actor At as Atendente
    actor Me as Mecânico
    actor Cl as Cliente (ou sistema externo)
    participant G as API Management
    participant A as API
    participant DB as Azure SQL
    participant H as Handlers do evento
    participant M as E-mail (Mailpit)

    At->>G: POST /prod/api/v1/service-orders {customerId, vehicleId}
    G->>A: repassa (JWT validado)
    A->>A: AttendantOnly, valida cliente e veículo
    A->>DB: grava OS em Recebida
    A-->>At: 201
    Note over A: métrica workshop.service_orders.opened

    Me->>G: POST .../{id}/diagnosis
    G->>A: repassa
    A->>DB: OS em Em diagnóstico + histórico
    A->>H: ServiceOrderStatusChangedEvent (depois do commit)
    H->>M: e-mail de status ao cliente
    H->>H: métrica de tempo no status anterior

    Me->>G: POST .../{id}/budget {serviços, peças}
    G->>A: repassa
    A->>DB: orçamento, reserva de estoque (rowversion), OS em Aguardando aprovação
    A->>H: evento → e-mail + métrica

    alt cliente decide com o token dele
        Cl->>G: POST /prod/api/v1/me/service-orders/{id}/budget-decision
    else sistema externo decide
        Cl->>G: POST /prod/api/v1/webhooks/budget-decisions + X-Api-Key
    end
    G->>A: repassa
    alt aprovado
        A->>DB: baixa o estoque reservado, OS em Em execução
    else recusado
        A->>DB: libera a reserva, OS em Cancelada
    end
    A->>H: evento → e-mail + métrica
    A-->>Cl: 200 (repetir a mesma decisão também é 200)
```
