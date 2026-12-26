using Fiap.Workshop.Application.Commons;
using Fiap.Workshop.Application.DTOs.Customer;
using Fiap.Workshop.Application.Interfaces.Repositories;
using Fiap.Workshop.Application.Interfaces.UseCases;
using Fiap.Workshop.Application.UseCases.Customers.ActivateCustomer.Boundaries;
using Fiap.Workshop.Application.UseCases.Customers.CreateCustomer.Boundaries;
using Fiap.Workshop.Application.UseCases.Customers.DeactivateCustomer.Boundaries;
using Fiap.Workshop.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Fiap.Workshop.IntegrationTests.Application.UseCases;

[Collection("Integration")]
public sealed class ActivateCustomerUseCaseIntegrationTests(DatabaseFixture fixture)
{
    private async Task<CustomerResponse> CreateCustomerAsync()
    {
        using var scope = fixture.Services.CreateScope();
        var createUseCase = scope.ServiceProvider.GetRequiredService<ICreateCustomerUseCase>();
        var input = new CreateCustomerInput(
            Guid.NewGuid(),
            "Integration Customer",
            TestData.Document(),
            TestData.Email(),
            TestData.ShortString(15)
        );
        var result = await createUseCase.Handle(input, CancellationToken.None);
        return result.Result.Should().BeOfType<CustomerResponse>().Subject;
    }

    private async Task<Output> DeactivateAsync(Guid customerId)
    {
        using var scope = fixture.Services.CreateScope();
        var useCase = scope.ServiceProvider.GetRequiredService<IDeactivateCustomerUseCase>();
        return await useCase.Handle(new DeactivateCustomerInput(Guid.NewGuid(), customerId, Guid.NewGuid()), CancellationToken.None);
    }

    private async Task<Output> ActivateAsync(Guid customerId)
    {
        using var scope = fixture.Services.CreateScope();
        var useCase = scope.ServiceProvider.GetRequiredService<IActivateCustomerUseCase>();
        return await useCase.Handle(new ActivateCustomerInput(Guid.NewGuid(), customerId, Guid.NewGuid()), CancellationToken.None);
    }

    private async Task<bool?> GetStoredIsActiveAsync(Guid customerId)
    {
        using var scope = fixture.Services.CreateScope();
        var customerRepository = scope.ServiceProvider.GetRequiredService<ICustomerRepository>();
        var found = await customerRepository.GetByIdAsync(customerId, CancellationToken.None);
        return found?.IsActive;
    }

    [Fact(DisplayName = "ActivateCustomerUseCase >> Should persist status >> When customer exists")]
    public async Task Handle_ShouldPersistStatus_WhenCustomerExists()
    {
        // Arrange
        var created = await CreateCustomerAsync();
        await DeactivateAsync(created.Id);

        // Act
        var result = await ActivateAsync(created.Id);

        // Assert
        result.ErrorMessages.Should().BeEmpty();
        result.Messages.Should().BeEmpty();
        result.Result.Should().BeOfType<CustomerResponse>().Which.IsActive.Should().Be(true);
        (await GetStoredIsActiveAsync(created.Id)).Should().Be(true);
    }

    [Fact(DisplayName = "ActivateCustomerUseCase >> Should succeed without changes >> When customer is already active")]
    public async Task Handle_ShouldSucceedWithoutChanges_WhenCustomerIsAlreadyActive()
    {
        // Arrange
        var created = await CreateCustomerAsync();
        await DeactivateAsync(created.Id);
        await ActivateAsync(created.Id);

        // Act
        var result = await ActivateAsync(created.Id);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Messages.Should().ContainSingle().Which.Should().Be("Customer already active");
        (await GetStoredIsActiveAsync(created.Id)).Should().Be(true);
    }

    [Fact(DisplayName = "ActivateCustomerUseCase >> Should fail >> When customer does not exist")]
    public async Task Handle_ShouldFail_WhenCustomerDoesNotExist()
    {
        // Act
        var result = await ActivateAsync(Guid.NewGuid());

        // Assert
        result.ErrorMessages.Should().ContainSingle().Which.Should().Be("Unable to find customer");
        result.Result.Should().BeNull();
    }
}
