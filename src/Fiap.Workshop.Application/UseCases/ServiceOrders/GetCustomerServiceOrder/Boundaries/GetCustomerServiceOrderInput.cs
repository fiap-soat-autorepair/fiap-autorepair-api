namespace Fiap.Workshop.Application.UseCases.ServiceOrders.GetCustomerServiceOrder.Boundaries;

public readonly struct GetCustomerServiceOrderInput(
    Guid correlationId,
    Guid customerId,
    Guid serviceOrderId
)
{
    public Guid CorrelationId { get; init; } = correlationId;
    public Guid CustomerId { get; init; } = customerId;
    public Guid ServiceOrderId { get; init; } = serviceOrderId;
}
