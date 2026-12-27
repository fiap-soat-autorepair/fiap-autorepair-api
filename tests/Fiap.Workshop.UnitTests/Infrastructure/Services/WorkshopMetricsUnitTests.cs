using System.Diagnostics.Metrics;
using Fiap.Workshop.Application.Interfaces.Services;
using Fiap.Workshop.Domain.Enums;
using Fiap.Workshop.Infrastructure.IoC;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using InfrastructureDependencyInjection = Fiap.Workshop.Infrastructure.IoC.DependencyInjection;

namespace Fiap.Workshop.UnitTests.Infrastructure.Services;

public sealed class WorkshopMetricsUnitTests : IDisposable
{
    private readonly ServiceProvider _provider;
    private readonly MeterListener _listener = new();
    private readonly List<(string Instrument, double Value, Dictionary<string, object?> Tags)> _measurements = [];

    public WorkshopMetricsUnitTests()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = "Server=localhost;Database=Test;"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);
        _provider = services.BuildServiceProvider();

        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == InfrastructureDependencyInjection.MeterName)
                listener.EnableMeasurementEvents(instrument);
        };
        _listener.SetMeasurementEventCallback<long>((instrument, value, tags, _) => Record(instrument, value, tags));
        _listener.SetMeasurementEventCallback<double>((instrument, value, tags, _) => Record(instrument, value, tags));
        _listener.Start();
    }

    private void Record(Instrument instrument, double value, ReadOnlySpan<KeyValuePair<string, object?>> tags) =>
        _measurements.Add((instrument.Name, value, tags.ToArray().ToDictionary(tag => tag.Key, tag => tag.Value)));

    private IWorkshopMetrics Metrics => _provider.GetRequiredService<IWorkshopMetrics>();

    public void Dispose()
    {
        _listener.Dispose();
        _provider.Dispose();
    }

    [Fact(DisplayName = "WorkshopMetrics >> Should count one opened service order >> When ServiceOrderOpened is called")]
    public void WorkshopMetrics_ShouldCountOneOpenedServiceOrder_WhenServiceOrderOpenedIsCalled()
    {
        // Act
        Metrics.ServiceOrderOpened();

        // Assert
        var measurement = Assert.Single(_measurements);
        Assert.Equal("workshop.service_orders.opened", measurement.Instrument);
        Assert.Equal(1, measurement.Value);
    }

    [Fact(DisplayName = "WorkshopMetrics >> Should record seconds tagged by status >> When a status change is recorded")]
    public void WorkshopMetrics_ShouldRecordSecondsTaggedByStatus_WhenAStatusChangeIsRecorded()
    {
        // Act
        Metrics.ServiceOrderStatusChanged(ServiceOrderStatus.Diagnosing, ServiceOrderStatus.AwaitingApproval, TimeSpan.FromMinutes(2));

        // Assert
        var measurement = Assert.Single(_measurements);
        Assert.Equal("workshop.service_orders.status.duration", measurement.Instrument);
        Assert.Equal(120, measurement.Value);
        Assert.Equal("Diagnosing", measurement.Tags["status"]);
        Assert.Equal("AwaitingApproval", measurement.Tags["next_status"]);
    }

    [Fact(DisplayName = "WorkshopMetrics >> Should count the failure tagged by integration >> When an integration fails")]
    public void WorkshopMetrics_ShouldCountTheFailureTaggedByIntegration_WhenAnIntegrationFails()
    {
        // Act
        Metrics.IntegrationFailed("email");

        // Assert
        var measurement = Assert.Single(_measurements);
        Assert.Equal("workshop.integrations.failures", measurement.Instrument);
        Assert.Equal(1, measurement.Value);
        Assert.Equal("email", measurement.Tags["integration"]);
    }
}
