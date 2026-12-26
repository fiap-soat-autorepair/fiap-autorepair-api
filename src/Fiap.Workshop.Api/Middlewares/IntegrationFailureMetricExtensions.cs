namespace Fiap.Workshop.Api.Middlewares;

public static class IntegrationFailureMetricExtensions
{
    public static TBuilder WithIntegrationFailureMetric<TBuilder>(this TBuilder builder, string integration)
        where TBuilder : IEndpointConventionBuilder
        => builder.WithMetadata(new IntegrationFailureMetricMetadata(integration));

    public static IApplicationBuilder UseIntegrationFailureMetrics(this IApplicationBuilder app)
        => app.UseMiddleware<IntegrationFailureMetricMiddleware>();
}
