using Fiap.Workshop.Api.Requests.Customers;
using Fiap.Workshop.Application.UseCases.Customers.ActivateCustomer.Boundaries;

namespace Fiap.Workshop.Api.Mappers;

public static class ActivateCustomerMapper
{
    public static ActivateCustomerInput MapToInput(this ActivateCustomerRequest request, Guid customerId, Guid changedBy)
    {
        return new(
            request.CorrelationId,
            customerId,
            changedBy
        );
    }
}
