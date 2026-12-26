namespace Fiap.Workshop.Application.UseCases.ServiceOrders.GetCustomerServiceOrders.Boundaries;

public readonly struct GetCustomerServiceOrdersInput(
    Guid correlationId,
    Guid customerId
)
{
    public Guid CorrelationId { get; init; } = correlationId;
    public Guid CustomerId { get; init; } = customerId;
}
