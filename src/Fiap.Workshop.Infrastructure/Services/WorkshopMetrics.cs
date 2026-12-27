using System.Diagnostics.Metrics;
using Fiap.Workshop.Application.Interfaces.Services;
using Fiap.Workshop.Domain.Enums;

namespace Fiap.Workshop.Infrastructure.Services;

internal sealed class WorkshopMetrics : IWorkshopMetrics
{
    public const string MeterName = Fiap.Workshop.Infrastructure.IoC.DependencyInjection.MeterName;

    private readonly Counter<long> _serviceOrdersOpened;
    private readonly Histogram<double> _statusDuration;
    private readonly Counter<long> _integrationFailures;

    public WorkshopMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create(MeterName);

        _serviceOrdersOpened = meter.CreateCounter<long>(
            "workshop.service_orders.opened",
            unit: "{service_order}",
            description: "Service orders opened.");

        _statusDuration = meter.CreateHistogram<double>(
            "workshop.service_orders.status.duration",
            unit: "s",
            description: "Time a service order spent in a status before moving to the next one.");

        _integrationFailures = meter.CreateCounter<long>(
            "workshop.integrations.failures",
            unit: "{failure}",
            description: "Failures talking to external integrations (e-mail, budget webhook).");
    }

    public void ServiceOrderOpened() => _serviceOrdersOpened.Add(1);

    public void ServiceOrderStatusChanged(ServiceOrderStatus previousStatus, ServiceOrderStatus currentStatus, TimeSpan timeInPreviousStatus) =>
        _statusDuration.Record(
            timeInPreviousStatus.TotalSeconds,
            new KeyValuePair<string, object?>("status", previousStatus.ToString()),
            new KeyValuePair<string, object?>("next_status", currentStatus.ToString()));

    public void IntegrationFailed(string integration) =>
        _integrationFailures.Add(1, new KeyValuePair<string, object?>("integration", integration));
}
