using Fiap.Workshop.Application.UseCases.ServiceOrders.ProcessBudgetDecision.Boundaries;

namespace Fiap.Workshop.Api.Requests.Me;

public sealed record CustomerBudgetDecisionRequest(
    Guid CorrelationId,
    BudgetDecision? Decision
);
