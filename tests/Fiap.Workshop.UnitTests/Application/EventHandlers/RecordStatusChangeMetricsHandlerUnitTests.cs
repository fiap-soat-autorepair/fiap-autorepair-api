using Fiap.Workshop.Application.EventHandlers.ServiceOrders;
using Fiap.Workshop.Application.Interfaces.Services;
using Fiap.Workshop.Domain.Enums;
using Fiap.Workshop.Domain.Events;
using Moq;
using Xunit;

namespace Fiap.Workshop.UnitTests.Application.EventHandlers;

public class RecordStatusChangeMetricsHandlerUnitTests
{
    private readonly Mock<IWorkshopMetrics> _metricsMock = new();
    private readonly RecordStatusChangeMetricsHandler _handler;

    public RecordStatusChangeMetricsHandlerUnitTests()
    {
        _handler = new(_metricsMock.Object);
    }

    private static ServiceOrderStatusChangedEvent CreateEvent(DateTime previousStatusSince, DateTime changedAt) => new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        ServiceOrderStatus.Diagnosing,
        ServiceOrderStatus.AwaitingApproval,
        changedAt,
        previousStatusSince
    );

    [Fact(DisplayName = "HandleAsync >> Should record the time spent in the previous status >> When status changes")]
    public async Task HandleAsync_ShouldRecordTheTimeSpentInThePreviousStatus_WhenStatusChanges()
    {
        // Arrange
        var domainEvent = CreateEvent(new DateTime(2026, 12, 20, 8, 0, 0), new DateTime(2026, 12, 20, 10, 30, 0));

        // Act
        await _handler.HandleAsync(domainEvent, CancellationToken.None);

        // Assert
        _metricsMock.Verify(x => x.ServiceOrderStatusChanged(
            ServiceOrderStatus.Diagnosing,
            ServiceOrderStatus.AwaitingApproval,
            TimeSpan.FromMinutes(150)), Times.Once);
    }

    [Fact(DisplayName = "HandleAsync >> Should record zero >> When the clock went backwards")]
    public async Task HandleAsync_ShouldRecordZero_WhenTheClockWentBackwards()
    {
        // Arrange
        var domainEvent = CreateEvent(new DateTime(2026, 12, 20, 10, 0, 0), new DateTime(2026, 12, 20, 9, 59, 0));

        // Act
        await _handler.HandleAsync(domainEvent, CancellationToken.None);

        // Assert
        _metricsMock.Verify(x => x.ServiceOrderStatusChanged(
            ServiceOrderStatus.Diagnosing,
            ServiceOrderStatus.AwaitingApproval,
            TimeSpan.Zero), Times.Once);
    }
}
