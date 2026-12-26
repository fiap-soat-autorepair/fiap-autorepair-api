using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Fiap.Workshop.FunctionalTests.Fixtures;
using FluentAssertions;
using Xunit;

namespace Fiap.Workshop.FunctionalTests.Authorization;

public sealed class AuthorizationPolicyTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly Guid AnyId = Guid.Parse("5b0c7a9e-1111-4c3a-9d2e-000000000001");

    public static TheoryData<string, string> StaffRoutes => new()
    {
        { "GET", "/api/v1/inventory-items" },
        { "GET", $"/api/v1/inventory-items/{AnyId}" },
        { "GET", "/api/v1/service-orders" },
        { "GET", $"/api/v1/service-orders/{AnyId}" },
        { "GET", $"/api/v1/service-orders/{AnyId}/status" },
        { "GET", "/api/v1/services" },
        { "GET", $"/api/v1/services/{AnyId}" },
        { "PATCH", $"/api/v1/users/{AnyId}/password" },
        { "GET", "/api/v1/customers" },
        { "POST", $"/api/v1/customers/{AnyId}/deactivation" },
        { "GET", "/api/v1/vehicles" },
        { "POST", $"/api/v1/service-orders/{AnyId}/diagnosis" },
        { "GET", "/api/v1/users" }
    };

    private async Task<HttpResponseMessage> SendAsync(string method, string path, string? token, object? body = null)
    {
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        if (body is not null || method is "POST" or "PUT" or "PATCH")
            request.Content = JsonContent.Create(body ?? new { });

        return await client.SendAsync(request);
    }

    [Theory(DisplayName = "Staff routes >> Should return 403 >> When the token belongs to a customer")]
    [MemberData(nameof(StaffRoutes))]
    public async Task StaffRoutes_ShouldReturnForbidden_WhenTokenBelongsToCustomer(string method, string path)
    {
        // Act
        var response = await SendAsync(method, path, TestTokens.Customer(factory));

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "Staff routes >> Should return 401 >> When there is no token")]
    [MemberData(nameof(StaffRoutes))]
    public async Task StaffRoutes_ShouldReturnUnauthorized_WhenThereIsNoToken(string method, string path)
    {
        // Act
        var response = await SendAsync(method, path, token: null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory(DisplayName = "Change password >> Should reach the validation >> When the token belongs to a staff member")]
    [InlineData("Admin")]
    [InlineData("Attendant")]
    [InlineData("Mechanic")]
    public async Task ChangePassword_ShouldReachValidation_WhenTokenBelongsToStaff(string role)
    {
        // Arrange
        var userId = Guid.NewGuid();

        // Act
        var response = await SendAsync("PATCH", $"/api/v1/users/{userId}/password", TestTokens.Staff(factory, role, userId), new { });

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact(DisplayName = "Change password >> Should return 403 >> When the user changes another user's password")]
    public async Task ChangePassword_ShouldReturnForbidden_WhenUserChangesAnotherUsersPassword()
    {
        // Arrange
        var body = new { correlationId = Guid.NewGuid(), currentPassword = "Current@123", newPassword = "NewPassword@123" };

        // Act
        var response = await SendAsync("PATCH", $"/api/v1/users/{Guid.NewGuid()}/password", TestTokens.Staff(factory, "Mechanic"), body);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Theory(DisplayName = "Anonymous routes >> Should stay open >> When the fallback policy is active")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/health/live")]
    public async Task AnonymousRoutes_ShouldStayOpen_WhenFallbackPolicyIsActive(string path)
    {
        // Act
        var response = await SendAsync("GET", path, token: null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
