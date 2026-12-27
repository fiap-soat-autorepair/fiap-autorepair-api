using Fiap.Workshop.Api.Endpoints;
using Fiap.Workshop.Api.Endpoints.Health;
using Fiap.Workshop.Api.IoC;
using Fiap.Workshop.Api.Middlewares;
using Fiap.Workshop.Application.IoC;
using Fiap.Workshop.Infrastructure.IoC;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console(new RenderedCompactJsonFormatter())
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, services, configuration) =>
{
    configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext();

    if (context.Configuration.IsOtlpExportEnabled())
        configuration.WriteTo.OpenTelemetry();
});

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddApi(builder.Configuration)
    .AddObservability(builder.Configuration);

var app = builder.Build();

app.MapOpenApi().AllowAnonymous();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/openapi/v1.json", "Fiap.Workshop API v1");
});
app.UseSerilogRequestLogging(options =>
{
    options.GetLevel = (httpContext, _, exception) =>
        exception is not null || httpContext.Response.StatusCode > 499 ? LogEventLevel.Error
        : httpContext.Request.Path.StartsWithSegments("/health") ? LogEventLevel.Verbose
        : LogEventLevel.Information;
});
app.UseExceptionHandler();
app.UseIntegrationFailureMetrics();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapMinimalApisV1();
app.MapHealthEndpoints();

app.Run();