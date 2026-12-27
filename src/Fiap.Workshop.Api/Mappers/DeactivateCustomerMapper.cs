using Fiap.Workshop.Api.Requests.Customers;
using Fiap.Workshop.Application.UseCases.Customers.DeactivateCustomer.Boundaries;

namespace Fiap.Workshop.Api.Mappers;

public static class DeactivateCustomerMapper
{
    public static DeactivateCustomerInput MapToInput(this DeactivateCustomerRequest request, Guid customerId, Guid changedBy)
    {
        return new(
            request.CorrelationId,
            customerId,
            changedBy
        );
    }
}
