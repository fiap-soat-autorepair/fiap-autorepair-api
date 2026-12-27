using Fiap.Workshop.Application.Abstractions;
using Fiap.Workshop.Application.Interfaces.Services;
using Fiap.Workshop.Domain.Events;

namespace Fiap.Workshop.Application.EventHandlers.ServiceOrders;

public sealed class RecordStatusChangeMetricsHandler(
    IWorkshopMetrics metrics
) : IDomainEventHandler<ServiceOrderStatusChangedEvent>
{
    private readonly IWorkshopMetrics _metrics = metrics;

    public Task HandleAsync(ServiceOrderStatusChangedEvent domainEvent, CancellationToken cancellationToken = default)
    {
        var timeInPreviousStatus = domainEvent.ChangedAt - domainEvent.PreviousStatusSince;

        _metrics.ServiceOrderStatusChanged(
            domainEvent.PreviousStatus,
            domainEvent.CurrentStatus,
            timeInPreviousStatus < TimeSpan.Zero ? TimeSpan.Zero : timeInPreviousStatus
        );

        return Task.CompletedTask;
    }
}
