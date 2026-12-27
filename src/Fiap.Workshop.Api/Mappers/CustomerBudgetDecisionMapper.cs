using Fiap.Workshop.Api.Requests.Me;
using Fiap.Workshop.Application.UseCases.ServiceOrders.ProcessBudgetDecision.Boundaries;

namespace Fiap.Workshop.Api.Mappers;

public static class CustomerBudgetDecisionMapper
{
    public static ProcessBudgetDecisionInput MapToInput(this CustomerBudgetDecisionRequest request, Guid serviceOrderId, Guid customerId)
    {
        return new(
            request.CorrelationId,
            serviceOrderId,
            request.Decision!.Value,
            customerId
        );
    }
}
