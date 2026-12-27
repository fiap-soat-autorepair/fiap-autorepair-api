using Fiap.Workshop.Application.Interfaces.Services;

namespace Fiap.Workshop.Api.Middlewares;

public sealed class IntegrationFailureMetricMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        var metadata = context.GetEndpoint()?.Metadata.GetMetadata<IntegrationFailureMetricMetadata>();

        if (metadata is not null)
        {
            context.Response.OnCompleted(() =>
            {
                if (context.Response.StatusCode >= StatusCodes.Status400BadRequest)
                    context.RequestServices.GetRequiredService<IWorkshopMetrics>().IntegrationFailed(metadata.Integration);

                return Task.CompletedTask;
            });
        }

        return next(context);
    }
}
