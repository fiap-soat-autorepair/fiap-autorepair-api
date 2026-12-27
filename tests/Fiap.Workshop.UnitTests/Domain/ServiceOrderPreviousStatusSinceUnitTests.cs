using Fiap.Workshop.Domain.Entities;
using Fiap.Workshop.Domain.Events;
using Xunit;

namespace Fiap.Workshop.UnitTests.Domain;

public class ServiceOrderPreviousStatusSinceUnitTests
{
    private static ServiceOrder CreateReceivedServiceOrder(DateTime openedAt) => new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        Guid.NewGuid(),
        "Engine noise",
        12000,
        openedAt,
        openedAt,
        openedAt
    );

    private static ServiceOrderStatusChangedEvent LastStatusChangedEvent(ServiceOrder serviceOrder) =>
        Assert.IsType<ServiceOrderStatusChangedEvent>(serviceOrder.GetDomainEvents()[^1]);

    [Fact(DisplayName = "ChangeStatus >> Should use OpenedAt as previous status start >> When it is the first transition")]
    public void ChangeStatus_ShouldUseOpenedAtAsPreviousStatusStart_WhenItIsTheFirstTransition()
    {
        // Arrange
        var openedAt = new DateTime(2026, 12, 20, 8, 0, 0);
        var serviceOrder = CreateReceivedServiceOrder(openedAt);

        // Act
        serviceOrder.StartDiagnosis("Worn brake pads", Guid.NewGuid());

        // Assert
        Assert.Equal(openedAt, LastStatusChangedEvent(serviceOrder).PreviousStatusSince);
    }

    [Fact(DisplayName = "ChangeStatus >> Should use the last history entry as previous status start >> When the order already changed status")]
    public void ChangeStatus_ShouldUseTheLastHistoryEntryAsPreviousStatusStart_WhenTheOrderAlreadyChangedStatus()
    {
        // Arrange
        var serviceOrder = CreateReceivedServiceOrder(new DateTime(2026, 12, 20, 8, 0, 0));
        serviceOrder.StartDiagnosis("Worn brake pads", Guid.NewGuid());
        var diagnosisStartedAt = serviceOrder.StatusHistory.Last().ChangedAt;

        // Act
        serviceOrder.AddBudget([], [], Guid.NewGuid());

        // Assert
        var statusChanged = LastStatusChangedEvent(serviceOrder);
        Assert.Equal(diagnosisStartedAt, statusChanged.PreviousStatusSince);
        Assert.True(statusChanged.ChangedAt >= statusChanged.PreviousStatusSince);
    }
}
