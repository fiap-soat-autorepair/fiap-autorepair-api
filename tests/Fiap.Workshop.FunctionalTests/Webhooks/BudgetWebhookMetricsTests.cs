using System.Net;
using System.Net.Http.Json;
using Fiap.Workshop.Application.Commons;
using Fiap.Workshop.Application.Interfaces.Services;
using Fiap.Workshop.Application.Interfaces.UseCases;
using Fiap.Workshop.Application.UseCases.ServiceOrders.ProcessBudgetDecision.Boundaries;
using Fiap.Workshop.FunctionalTests.Fixtures;
using FluentAssertions;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace Fiap.Workshop.FunctionalTests.Webhooks;

public sealed class BudgetWebhookMetricsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string ApiKey = "CHANGE_THIS_WEBHOOK_API_KEY_IN_PRODUCTION";

    private readonly Mock<IWorkshopMetrics> _metricsMock = new();
    private readonly Mock<IProcessBudgetDecisionUseCase> _useCaseMock = new();
    private readonly TaskCompletionSource _failureRecorded = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private Task<HttpResponseMessage> PostAsync(string apiKey) =>
        PostAsync(apiKey, JsonContent.Create(new { correlationId = Guid.NewGuid(), serviceOrderId = Guid.NewGuid(), decision = 0 }));

    private async Task<HttpResponseMessage> PostAsync(string apiKey, HttpContent content)
    {
        _metricsMock.Setup(x => x.IntegrationFailed(It.IsAny<string>()))
            .Callback(() => _failureRecorded.TrySetResult());

        using var client = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(_metricsMock.Object);
            services.AddScoped(_ => _useCaseMock.Object);
        })).CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/webhooks/budget-decisions")
        {
            Content = content
        };
        request.Headers.Add("X-Api-Key", apiKey);

        return await client.SendAsync(request);
    }

    [Fact(DisplayName = "POST /webhooks/budget-decisions >> Should count an integration failure >> When the API key is wrong")]
    public async Task BudgetWebhook_ShouldCountAnIntegrationFailure_WhenTheApiKeyIsWrong()
    {
        // Act
        var response = await PostAsync("wrong-key");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        await _failureRecorded.Task.WaitAsync(TimeSpan.FromSeconds(5));
        _metricsMock.Verify(x => x.IntegrationFailed(Integrations.BudgetWebhook), Times.Once);
    }

    [Fact(DisplayName = "POST /webhooks/budget-decisions >> Should count an integration failure >> When processing fails")]
    public async Task BudgetWebhook_ShouldCountAnIntegrationFailure_WhenProcessingFails()
    {
        // Arrange
        Output failed = new();
        failed.AddErrorMessage("Unable to find service order");
        _useCaseMock.Setup(x => x.Handle(It.IsAny<ProcessBudgetDecisionInput>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(failed);

        // Act
        var response = await PostAsync(ApiKey);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await _failureRecorded.Task.WaitAsync(TimeSpan.FromSeconds(5));
        _metricsMock.Verify(x => x.IntegrationFailed(Integrations.BudgetWebhook), Times.Once);
    }

    [Fact(DisplayName = "POST /webhooks/budget-decisions >> Should count an integration failure >> When the body is malformed")]
    public async Task BudgetWebhook_ShouldCountAnIntegrationFailure_WhenTheBodyIsMalformed()
    {
        // Act
        var response = await PostAsync(ApiKey, new StringContent("{ broken", System.Text.Encoding.UTF8, "application/json"));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        await _failureRecorded.Task.WaitAsync(TimeSpan.FromSeconds(5));
        _metricsMock.Verify(x => x.IntegrationFailed(Integrations.BudgetWebhook), Times.Once);
        _useCaseMock.Verify(x => x.Handle(It.IsAny<ProcessBudgetDecisionInput>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "POST /webhooks/budget-decisions >> Should not count a failure >> When the decision is applied")]
    public async Task BudgetWebhook_ShouldNotCountAFailure_WhenTheDecisionIsApplied()
    {
        // Arrange
        _useCaseMock.Setup(x => x.Handle(It.IsAny<ProcessBudgetDecisionInput>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Output());

        // Act
        var response = await PostAsync(ApiKey);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        await Task.Delay(TimeSpan.FromMilliseconds(300));
        _metricsMock.Verify(x => x.IntegrationFailed(It.IsAny<string>()), Times.Never);
    }
}
