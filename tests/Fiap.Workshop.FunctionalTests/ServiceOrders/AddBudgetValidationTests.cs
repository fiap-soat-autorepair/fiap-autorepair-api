using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Fiap.Workshop.Application.Commons;
using Fiap.Workshop.Application.Interfaces.UseCases;
using Fiap.Workshop.Application.UseCases.ServiceOrders.AddBudget.Boundaries;
using Fiap.Workshop.FunctionalTests.Fixtures;
using FluentAssertions;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace Fiap.Workshop.FunctionalTests.ServiceOrders;

public sealed class AddBudgetValidationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly Mock<IAddBudgetUseCase> _useCaseMock = new();

    private async Task<HttpResponseMessage> PostBudgetAsync(object body)
    {
        using var client = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddScoped(_ => _useCaseMock.Object))).CreateClient();

        using var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/service-orders/{Guid.NewGuid()}/budget")
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", TestTokens.Staff(factory, "Mechanic"));

        return await client.SendAsync(request);
    }

    [Fact(DisplayName = "POST /service-orders/{id}/budget >> Should return 400 without calling the use case >> When the same inventory item appears twice")]
    public async Task AddBudget_ShouldReturn400WithoutCallingTheUseCase_WhenTheSameInventoryItemAppearsTwice()
    {
        // Arrange
        var inventoryItemId = Guid.NewGuid();
        var body = new
        {
            correlationId = Guid.NewGuid(),
            services = Array.Empty<object>(),
            parts = new[]
            {
                new { inventoryItemId, quantity = 2 },
                new { inventoryItemId, quantity = 3 }
            }
        };

        // Act
        var response = await PostBudgetAsync(body);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Each inventory item can appear only once in the budget.");
        _useCaseMock.Verify(x => x.Handle(It.IsAny<AddBudgetInput>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact(DisplayName = "POST /service-orders/{id}/budget >> Should reach the use case >> When every inventory item appears once")]
    public async Task AddBudget_ShouldReachTheUseCase_WhenEveryInventoryItemAppearsOnce()
    {
        // Arrange
        _useCaseMock.Setup(x => x.Handle(It.IsAny<AddBudgetInput>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Output());

        var body = new
        {
            correlationId = Guid.NewGuid(),
            services = Array.Empty<object>(),
            parts = new[]
            {
                new { inventoryItemId = Guid.NewGuid(), quantity = 2 },
                new { inventoryItemId = Guid.NewGuid(), quantity = 3 }
            }
        };

        // Act
        var response = await PostBudgetAsync(body);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        _useCaseMock.Verify(x => x.Handle(It.Is<AddBudgetInput>(input => input.Parts.Count == 2), It.IsAny<CancellationToken>()), Times.Once);
    }
}
