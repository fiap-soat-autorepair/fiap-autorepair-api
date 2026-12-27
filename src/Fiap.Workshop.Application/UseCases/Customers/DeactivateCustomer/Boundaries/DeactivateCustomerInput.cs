namespace Fiap.Workshop.Application.UseCases.Customers.DeactivateCustomer.Boundaries;

public sealed record DeactivateCustomerInput(
    Guid CorrelationId,
    Guid CustomerId,
    Guid ChangedBy
);
