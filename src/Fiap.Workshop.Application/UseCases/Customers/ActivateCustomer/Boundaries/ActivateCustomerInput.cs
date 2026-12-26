namespace Fiap.Workshop.Application.UseCases.Customers.ActivateCustomer.Boundaries;

public sealed record ActivateCustomerInput(
    Guid CorrelationId,
    Guid CustomerId,
    Guid ChangedBy
);
