using System.Diagnostics.CodeAnalysis;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using InfrastructureDependencyInjection = Fiap.Workshop.Infrastructure.IoC.DependencyInjection;

namespace Fiap.Workshop.Api.IoC;

[ExcludeFromCodeCoverage]
public static class ObservabilityExtensions
{
    public const string OtlpEndpointKey = "OTEL_EXPORTER_OTLP_ENDPOINT";

    private const string DefaultServiceName = "fiap-autorepair-api";

    public static bool IsOtlpExportEnabled(this IConfiguration configuration) =>
        !string.IsNullOrWhiteSpace(configuration[OtlpEndpointKey]);

    public static IServiceCollection AddObservability(this IServiceCollection services, IConfiguration configuration)
    {
        var exportEnabled = configuration.IsOtlpExportEnabled();

        services.AddOpenTelemetry()
            .ConfigureResource(resource => resource
                .AddService(configuration["OTEL_SERVICE_NAME"] ?? DefaultServiceName)
                .AddAttributes([
                    new KeyValuePair<string, object>(
                        "deployment.environment.name",
                        configuration["ASPNETCORE_ENVIRONMENT"] ?? "Production")
                ]))
            .WithTracing(tracing =>
            {
                tracing
                    .AddAspNetCoreInstrumentation(options =>
                        options.Filter = context => !context.Request.Path.StartsWithSegments("/health"))
                    .AddHttpClientInstrumentation()
                    .AddSqlClientInstrumentation();

                if (exportEnabled)
                    tracing.AddOtlpExporter();
            })
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddMeter(InfrastructureDependencyInjection.MeterName);

                if (exportEnabled)
                    metrics.AddOtlpExporter();
            });

        return services;
    }
}
