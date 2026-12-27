# Banco de dados — modelagem e justificativa

> Fase 3, ticket 47. O schema completo e idempotente está em [`db/init.sql`](../../db/init.sql), que é a fonte única de verdade. O mesmo arquivo é usado pelo docker-compose, pelo Job do cluster, pelos testes de integração da API e pelos testes de integração da function de autenticação.

## Escolha: Azure SQL Database (SQL Server)

**Decisão:** banco relacional gerenciado, Azure SQL Database na oferta gratuita, com um banco para homologação e outro para produção no mesmo servidor lógico.

**Por que relacional:**

- **O domínio é cheio de relacionamentos com integridade obrigatória.** Uma OS pertence a um cliente e a um veículo desse cliente, aponta para itens do catálogo (serviços e peças) e tem um histórico de status assinado por um usuário. Chaves estrangeiras garantem isso no banco, e não só no código.
- **Algumas operações precisam de transação.** Aprovar um orçamento muda o status da OS, grava o histórico e mexe na reserva de estoque das peças. Ou tudo isso acontece, ou nada acontece. Cada use case grava com um único `SaveChanges`, que o SQL Server executa numa transação.
- **As regras de unicidade são de negócio:** CPF/CNPJ, e-mail e telefone do cliente, placa do veículo, código de serviço e de peça, e-mail de usuário. Índices únicos impedem duplicidade mesmo com duas requisições simultâneas, coisa que uma checagem só no código não consegue garantir.
- **O sistema já usa SQL Server desde a Fase 1** (EF Core e `Microsoft.Data.SqlClient` na function). Trocar de banco agora custaria uma migração sem ganho para o problema.

**Por que Azure SQL na oferta gratuita:**

- Cada banco tem uma cota mensal de computação e 32 GB de armazenamento sem custo, e a assinatura pode ter até 10 bancos nessa oferta. Isso cobre homologação e produção dentro do crédito do Azure for Students.
- O banco é serverless com **auto-pause**: sem requisições, ele para de consumir computação. A primeira conexão depois da pausa leva até cerca de 1 minuto, e por isso API e function usam retry na conexão (`EnableRetryOnFailure` no EF; retry configurável do SqlClient na function). Pelo mesmo motivo, o monitor de uptime aponta para `/health/live` e nunca para `/health/ready`, que consulta o banco e impediria a pausa.
- Backup, alta disponibilidade e atualização do motor ficam com a Azure.

**Alternativas descartadas:**

| Alternativa | Por que não |
|---|---|
| Azure Database for PostgreSQL (Flexible Server) | Atenderia o modelo relacional, mas exigiria trocar o provider do EF, revalidar os tipos e reescrever o `init.sql`, sem ganho para o problema. |
| Azure Cosmos DB (documentos) | O modelo é relacional, com transações que envolvem mais de um agregado (OS e estoque). Num banco de documentos, a integridade referencial e a unicidade passariam para o código. |
| SQL Server num contêiner dentro do AKS | Backup, disco persistente e atualização ficariam com o time, e o banco disputaria a pouca cota de vCPU do cluster (ver ADR de homologação e produção no mesmo cluster). |

## Diagrama ER

```mermaid
erDiagram
    Users ||--o{ RefreshTokens : "possui"
    Users ||--o{ ServiceOrders : "abre (CreatedBy)"
    Users ||--o{ ServiceOrderStatusHistories : "altera (ChangedBy)"
    Customers ||--o{ Vehicles : "possui"
    Customers ||--o{ ServiceOrders : "solicita"
    Vehicles ||--o{ ServiceOrders : "é atendido em"
    ServiceOrders ||--o{ ServiceOrderServices : "contém"
    ServiceOrders ||--o{ ServiceOrderParts : "contém"
    ServiceOrders ||--o{ ServiceOrderStatusHistories : "registra"
    Services ||--o{ ServiceOrderServices : "é orçado em"
    InventoryItems ||--o{ ServiceOrderParts : "é reservado em"

    Users {
        uniqueidentifier Id PK
        nvarchar Email UK
        nvarchar Name
        nvarchar Password "hash BCrypt"
        nvarchar Role "Admin, Attendant, Mechanic, System"
    }
    RefreshTokens {
        uniqueidentifier Id PK
        uniqueidentifier UserId FK
        nvarchar TokenHash UK "SHA-256"
        datetime2 ExpiresAt
        datetime2 RevokedAt "nulo se ativo"
        uniqueidentifier ReplacedByTokenId "rotação"
    }
    Customers {
        uniqueidentifier Id PK
        nvarchar Name
        nvarchar Document UK "CPF ou CNPJ, só dígitos"
        nvarchar Email UK
        nvarchar Phone UK
        bit IsActive "bloqueia o login por CPF"
    }
    Vehicles {
        uniqueidentifier Id PK
        uniqueidentifier CustomerId FK
        nvarchar LicensePlate UK
        nvarchar Brand
        nvarchar Model
        int ManufactureYear
        int ModelYear
    }
    Services {
        uniqueidentifier Id PK
        nvarchar Code UK
        nvarchar Name
        decimal BasePrice
        smallint EstimatedDuration
        int ExecutionCount
        bit IsActive
    }
    InventoryItems {
        uniqueidentifier Id PK
        nvarchar Code UK
        nvarchar Name
        int QuantityOnHand
        int ReservedQuantity
        int MinimumStock
        decimal UnitPrice
        bit IsActive
        rowversion RowVersion "concorrência otimista"
    }
    ServiceOrders {
        uniqueidentifier Id PK
        uniqueidentifier CustomerId FK
        uniqueidentifier VehicleId FK
        uniqueidentifier CreatedBy FK
        nvarchar Status "indexado"
        decimal Subtotal
        decimal Discount
        decimal Total
        datetime2 OpenedAt
        datetime2 ClosedAt
    }
    ServiceOrderServices {
        uniqueidentifier Id PK
        uniqueidentifier ServiceOrderId FK
        uniqueidentifier ServiceId FK
        nvarchar Name "cópia do catálogo"
        decimal UnitPrice "cópia do catálogo"
        int Quantity
        smallint EstimatedDuration
        smallint ActualDuration
    }
    ServiceOrderParts {
        uniqueidentifier Id PK
        uniqueidentifier ServiceOrderId FK
        uniqueidentifier InventoryItemId FK
        nvarchar Name "cópia do catálogo"
        decimal UnitPrice "cópia do catálogo"
        int Quantity
    }
    ServiceOrderStatusHistories {
        uniqueidentifier Id PK
        uniqueidentifier ServiceOrderId FK
        nvarchar PreviousStatus
        nvarchar CurrentStatus
        uniqueidentifier ChangedBy FK
        datetime2 ChangedAt
    }
```

Toda tabela também tem `CreatedAt` e `UpdatedAt`, omitidos do diagrama para não poluir.

## Relacionamentos

- **Cliente → veículos → OS.** Um cliente tem vários veículos e várias OS, e cada OS aponta para o cliente e para o veículo. O `CustomerId` fica duplicado na OS de propósito: a consulta "OS do cliente" (área do cliente, `/me/service-orders`) não precisa passar pelo veículo, e o histórico continua correto se um dia o veículo trocar de dono.
- **OS → itens de serviço e de peça.** Os itens **copiam** nome, descrição e preço do catálogo no momento do orçamento. Se o preço de um serviço mudar depois, o orçamento já aprovado continua com o valor combinado com o cliente. A chave estrangeira para o catálogo continua existindo, para rastreabilidade e para impedir excluir um item de catálogo já usado.
- **OS → histórico de status.** Cada transição grava status anterior, status novo, quem alterou e quando. O histórico é a base do tempo médio por status (ticket 46) e aparece no acompanhamento da OS. Transições feitas por integrações (webhook de orçamento, decisão do cliente pela área logada) ficam no usuário de sistema `System`.
- **Usuários → tokens de refresh.** Só se guarda o hash SHA-256 do token. A coluna `ReplacedByTokenId` registra a rotação (qual token substituiu qual). Detectar reuso de um token já rotacionado e revogar a família inteira não está implementado (`CONTEXT.md` §9).

**Regras de exclusão:** itens e histórico de uma OS são excluídos em cascata com a OS, porque não existem sem ela. Tokens de refresh também, com o usuário. Todo o resto é `NO ACTION`: não se exclui cliente com veículo, veículo com OS, nem item de catálogo usado em alguma OS. Os use cases de exclusão checam isso antes e devolvem um erro legível, e a chave estrangeira garante a regra se algum caminho esquecer.

## Consistência

| Mecanismo | Onde | O que garante |
|---|---|---|
| Chaves estrangeiras | todas as relações do diagrama | nenhuma OS órfã, nenhum item apontando para catálogo inexistente |
| Índices únicos | documento, e-mail e telefone do cliente; placa; códigos de catálogo; e-mail de usuário; hash do refresh token | sem duplicidade mesmo com requisições simultâneas |
| Transação por use case | um `SaveChanges` por use case | status, histórico e estoque mudam juntos ou não mudam |
| Concorrência otimista (`rowversion`) | `InventoryItems` | duas OS reservando a mesma peça ao mesmo tempo não passam do estoque: a segunda gravação falha em vez de sobrescrever a reserva da primeira |
| Invariantes de domínio | entidades (`InventoryItem.Reserve`, transições de status da OS etc.) | regras que dependem de estado, como reservar acima do disponível ou pular etapas do fluxo da OS |

**Como funciona a concorrência no estoque.** O repositório lê o item sem rastreamento e guarda o `RowVersion` lido. Ao gravar, devolve esse valor ao model, e o EF inclui `WHERE RowVersion = @lido` no `UPDATE`. Se outra requisição gravou o item no meio do caminho, o `UPDATE` não encontra a linha e a gravação falha. O use case responde com o erro de persistência que já existia, e a exceção de concorrência aparece no log. O domínio não conhece a coluna.

## Performance

Índices existentes e a consulta que cada um atende:

| Índice | Consulta |
|---|---|
| `Customers (Document)` único | busca por CPF/CNPJ: login por CPF (function), consulta pública de OS, checagem de duplicidade |
| `Vehicles (LicensePlate)` único | consulta pública de OS por placa, checagem de duplicidade |
| `Vehicles (CustomerId)` | veículos de um cliente; checagem antes de excluir cliente |
| `ServiceOrders (CustomerId)` | OS do cliente (área logada e consulta pública) |
| `ServiceOrders (VehicleId)` | OS de um veículo; checagem antes de excluir veículo |
| `ServiceOrders (Status)` | listagem de funcionários, que filtra pelos status em aberto. Com o tempo, a maior parte das OS fica `Delivered`, e o índice evita varrer o histórico inteiro |
| `ServiceOrderParts (ServiceOrderId)`, `ServiceOrderServices (ServiceOrderId)`, `ServiceOrderStatusHistories (ServiceOrderId)` | carregar a OS com itens e histórico (um `Include` por coleção) |
| `ServiceOrderParts (InventoryItemId)`, `ServiceOrderServices (ServiceId)` | checagem antes de excluir item de catálogo |
| `RefreshTokens (TokenHash)` único, `RefreshTokens (UserId)` | renovação de sessão e revogação da família |

**Índices propostos no refinamento e não criados.** No refinamento da Fase 3, o assistente tinha proposto, e o usuário aceitado, índices em `ServiceOrderStatusHistories (ServiceOrderId, ChangedAt)` e `ServiceOrders (CreatedAt)`, pensando no tempo médio por status e no volume diário de OS. Na implementação, o assistente verificou que nenhuma consulta usaria esses índices: o histórico já é carregado inteiro junto com a OS, pelo índice em `ServiceOrderId`, e as duas métricas saem da instrumentação do ticket 46 (OpenTelemetry), não de consultas SQL. Pela regra do projeto de não criar estrutura sem caminho real de uso, o assistente criou no lugar o índice em `Status`, que atende uma consulta existente. **Decisão a revisar pelo usuário.**

## Limitações conhecidas

- **Horários no fuso de Brasília** (`DateTime.Now`), não em UTC. Com várias unidades em fusos diferentes, UTC seria o correto, mas a troca mexe no sistema inteiro. Descartado por agora no refinamento.
- **A pasta `Migrations/` do EF está desatualizada** e não é usada. O schema vem só do `init.sql`, com um `ALTER` protegido por `IF NOT EXISTS` para cada mudança, para que o script rode de novo sobre um banco existente.
- **Corrida na renovação de sessão** (`RefreshTokens` sem `rowversion`): registrada no `CONTEXT.md` §9, item 14. A janela é pequena e não dá escalada de privilégio.
