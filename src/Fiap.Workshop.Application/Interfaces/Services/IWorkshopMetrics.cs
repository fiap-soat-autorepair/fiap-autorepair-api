using Fiap.Workshop.Domain.Enums;

namespace Fiap.Workshop.Application.Interfaces.Services;

public interface IWorkshopMetrics
{
    void ServiceOrderOpened();

    void ServiceOrderStatusChanged(ServiceOrderStatus previousStatus, ServiceOrderStatus currentStatus, TimeSpan timeInPreviousStatus);

    void IntegrationFailed(string integration);
}
