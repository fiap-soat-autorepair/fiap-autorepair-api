using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Fiap.Workshop.Application.Interfaces.Repositories;
using Fiap.Workshop.Application.UseCases.ServiceOrders.ProcessBudgetDecision.Boundaries;
using Fiap.Workshop.Domain.Entities;
using Fiap.Workshop.FunctionalTests.Fixtures;
using FluentAssertions;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace Fiap.Workshop.FunctionalTests.CustomerArea;

public sealed class MeEndpointsTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly Mock<ICustomerRepository> _customerRepositoryMock = new();
    private readonly Mock<IServiceOrderRepository> _serviceOrderRepositoryMock = new();

    private static Customer CreateCustomer(Guid id, bool isActive) => new(
        id,
        "Maria Silva",
        "12345678909",
        "maria@example.com",
        "11999999999",
        isActive,
        DateTime.Now,
        DateTime.Now
    );

    private static ServiceOrder CreateServiceOrder(Guid customerId) => new(
        Guid.NewGuid(),
        customerId,
        Guid.NewGuid(),
        Guid.NewGuid(),
        "Engine noise",
        12000,
        DateTime.Now,
        DateTime.Now,
        DateTime.Now
    );

    private void SetupCustomer(Guid customerId, Customer? customer) =>
        _customerRepositoryMock.Setup(x => x.GetByIdAsync(customerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);

    private Task<HttpResponseMessage> GetAsync(string path, string? token) => SendAsync(HttpMethod.Get, path, token);

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string? token, object? body = null)
    {
        using var client = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddScoped(_ => _customerRepositoryMock.Object);
            services.AddScoped(_ => _serviceOrderRepositoryMock.Object);
        })).CreateClient();

        using var request = new HttpRequestMessage(method, path);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        return await client.SendAsync(request);
    }

    [Fact(DisplayName = "GET /me/service-orders >> Should return the customer's orders >> When the customer is active")]
    public async Task GetServiceOrders_ShouldReturnOrders_WhenCustomerIsActive()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var serviceOrder = CreateServiceOrder(customerId);
        SetupCustomer(customerId, CreateCustomer(customerId, isActive: true));
        _serviceOrderRepositoryMock.Setup(x => x.GetAllByCustomerIdAsync(customerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([serviceOrder]);

        // Act
        var response = await GetAsync("/api/v1/me/service-orders", TestTokens.Customer(factory, customerId));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Contain(serviceOrder.Id.ToString());
    }

    [Fact(DisplayName = "GET /me/service-orders >> Should return 403 >> When the customer is inactive")]
    public async Task GetServiceOrders_ShouldReturnForbidden_WhenCustomerIsInactive()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        SetupCustomer(customerId, CreateCustomer(customerId, isActive: false));

        // Act
        var response = await GetAsync("/api/v1/me/service-orders", TestTokens.Customer(factory, customerId));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        _serviceOrderRepositoryMock.Verify(x => x.GetAllByCustomerIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact(DisplayName = "GET /me/service-orders >> Should return 403 >> When the customer no longer exists")]
    public async Task GetServiceOrders_ShouldReturnForbidden_WhenCustomerNoLongerExists()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        SetupCustomer(customerId, null);

        // Act
        var response = await GetAsync("/api/v1/me/service-orders", TestTokens.Customer(factory, customerId));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "Customer routes >> Should return 403 >> When the token belongs to a staff member")]
    [InlineData("Admin")]
    [InlineData("Attendant")]
    [InlineData("Mechanic")]
    public async Task CustomerRoutes_ShouldReturnForbidden_WhenTokenBelongsToStaff(string role)
    {
        // Act
        var list = await GetAsync("/api/v1/me/service-orders", TestTokens.Staff(factory, role));
        var single = await GetAsync($"/api/v1/me/service-orders/{Guid.NewGuid()}", TestTokens.Staff(factory, role));

        // Assert
        list.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        single.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        _customerRepositoryMock.Verify(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact(DisplayName = "Customer routes >> Should return 401 >> When there is no token")]
    public async Task CustomerRoutes_ShouldReturnUnauthorized_WhenThereIsNoToken()
    {
        // Act
        var list = await GetAsync("/api/v1/me/service-orders", token: null);
        var single = await GetAsync($"/api/v1/me/service-orders/{Guid.NewGuid()}", token: null);

        // Assert
        list.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        single.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact(DisplayName = "GET /me/service-orders/{id} >> Should return the order >> When it belongs to the customer")]
    public async Task GetServiceOrder_ShouldReturnOrder_WhenItBelongsToCustomer()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var serviceOrder = CreateServiceOrder(customerId);
        SetupCustomer(customerId, CreateCustomer(customerId, isActive: true));
        _serviceOrderRepositoryMock.Setup(x => x.GetByIdAsync(serviceOrder.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(serviceOrder);

        // Act
        var response = await GetAsync($"/api/v1/me/service-orders/{serviceOrder.Id}", TestTokens.Customer(factory, customerId));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync()).Should().Contain(serviceOrder.Id.ToString());
    }

    [Fact(DisplayName = "GET /me/service-orders/{id} >> Should return 404 >> When the order belongs to another customer")]
    public async Task GetServiceOrder_ShouldReturnNotFound_WhenOrderBelongsToAnotherCustomer()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var serviceOrder = CreateServiceOrder(Guid.NewGuid());
        SetupCustomer(customerId, CreateCustomer(customerId, isActive: true));
        _serviceOrderRepositoryMock.Setup(x => x.GetByIdAsync(serviceOrder.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(serviceOrder);

        // Act
        var response = await GetAsync($"/api/v1/me/service-orders/{serviceOrder.Id}", TestTokens.Customer(factory, customerId));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private static ServiceOrder CreateAwaitingApprovalServiceOrder(Guid customerId)
    {
        var serviceOrder = CreateServiceOrder(customerId);
        serviceOrder.StartDiagnosis("Worn brake pads", Guid.NewGuid());
        serviceOrder.AddBudget([], [], Guid.NewGuid());
        return serviceOrder;
    }

    private static string BudgetDecisionPath(Guid serviceOrderId) => $"/api/v1/me/service-orders/{serviceOrderId}/budget-decision";

    [Fact(DisplayName = "POST /me/service-orders/{id}/budget-decision >> Should approve >> When the order belongs to the customer")]
    public async Task BudgetDecision_ShouldApprove_WhenOrderBelongsToCustomer()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var serviceOrder = CreateAwaitingApprovalServiceOrder(customerId);
        SetupCustomer(customerId, CreateCustomer(customerId, isActive: true));
        _serviceOrderRepositoryMock.Setup(x => x.GetByIdAsync(serviceOrder.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(serviceOrder);
        _serviceOrderRepositoryMock.Setup(x => x.UnitOfWork.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var response = await SendAsync(HttpMethod.Post, BudgetDecisionPath(serviceOrder.Id), TestTokens.Customer(factory, customerId),
            new { correlationId = Guid.NewGuid(), decision = BudgetDecision.Approved });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("InProgress");
        body.Should().NotContain("changedBy").And.NotContain("createdBy");
        _serviceOrderRepositoryMock.Verify(x => x.UpdateAsync(serviceOrder, It.IsAny<CancellationToken>()), Times.Once());
    }

    [Fact(DisplayName = "POST /me/service-orders/{id}/budget-decision >> Should return 400 >> When the order belongs to another customer")]
    public async Task BudgetDecision_ShouldReturnBadRequest_WhenOrderBelongsToAnotherCustomer()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        var serviceOrder = CreateAwaitingApprovalServiceOrder(Guid.NewGuid());
        SetupCustomer(customerId, CreateCustomer(customerId, isActive: true));
        _serviceOrderRepositoryMock.Setup(x => x.GetByIdAsync(serviceOrder.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(serviceOrder);

        // Act
        var response = await SendAsync(HttpMethod.Post, BudgetDecisionPath(serviceOrder.Id), TestTokens.Customer(factory, customerId),
            new { correlationId = Guid.NewGuid(), decision = BudgetDecision.Approved });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Unable to find service order");
        _serviceOrderRepositoryMock.Verify(x => x.UpdateAsync(It.IsAny<ServiceOrder>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact(DisplayName = "POST /me/service-orders/{id}/budget-decision >> Should return 400 >> When the decision is missing")]
    public async Task BudgetDecision_ShouldReturnBadRequest_WhenDecisionIsMissing()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        SetupCustomer(customerId, CreateCustomer(customerId, isActive: true));

        // Act
        var response = await SendAsync(HttpMethod.Post, BudgetDecisionPath(Guid.NewGuid()), TestTokens.Customer(factory, customerId),
            new { correlationId = Guid.NewGuid() });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        _serviceOrderRepositoryMock.Verify(x => x.GetByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()), Times.Never());
    }

    [Fact(DisplayName = "POST /me/service-orders/{id}/budget-decision >> Should return 403 >> When the customer is inactive")]
    public async Task BudgetDecision_ShouldReturnForbidden_WhenCustomerIsInactive()
    {
        // Arrange
        var customerId = Guid.NewGuid();
        SetupCustomer(customerId, CreateCustomer(customerId, isActive: false));

        // Act
        var response = await SendAsync(HttpMethod.Post, BudgetDecisionPath(Guid.NewGuid()), TestTokens.Customer(factory, customerId),
            new { correlationId = Guid.NewGuid(), decision = BudgetDecision.Approved });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact(DisplayName = "POST /me/service-orders/{id}/budget-decision >> Should return 403 >> When the token belongs to a staff member")]
    public async Task BudgetDecision_ShouldReturnForbidden_WhenTokenBelongsToStaff()
    {
        // Act
        var response = await SendAsync(HttpMethod.Post, BudgetDecisionPath(Guid.NewGuid()), TestTokens.Staff(factory, "Attendant"),
            new { correlationId = Guid.NewGuid(), decision = BudgetDecision.Approved });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
