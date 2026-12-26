using Fiap.Workshop.Application.Commons;
using Fiap.Workshop.Application.DTOs.Customer;
using Fiap.Workshop.Application.DTOs.ServiceOrder;
using Fiap.Workshop.Application.DTOs.Vehicle;
using Fiap.Workshop.Application.Interfaces.Repositories;
using Fiap.Workshop.Application.Interfaces.UseCases;
using Fiap.Workshop.Application.UseCases.Customers.CreateCustomer.Boundaries;
using Fiap.Workshop.Application.UseCases.ServiceOrders.CreateServiceOrder.Boundaries;
using Fiap.Workshop.Application.UseCases.ServiceOrders.GetCustomerServiceOrders.Boundaries;
using Fiap.Workshop.Application.UseCases.Vehicles.CreateVehicle.Boundaries;
using Fiap.Workshop.Domain.Entities;
using Fiap.Workshop.Domain.Enums;
using Fiap.Workshop.IntegrationTests.Fixtures;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Fiap.Workshop.IntegrationTests.Application.UseCases;

[Collection("Integration")]
public sealed class GetCustomerServiceOrdersUseCaseIntegrationTests(DatabaseFixture fixture)
{
    private async Task<Guid> CreateCustomerAsync()
    {
        using var scope = fixture.Services.CreateScope();
        var useCase = scope.ServiceProvider.GetRequiredService<ICreateCustomerUseCase>();
        var input = new CreateCustomerInput(Guid.NewGuid(), "Customer Area Owner", TestData.Document(), TestData.Email(), TestData.ShortString(15));
        var result = await useCase.Handle(input, CancellationToken.None);
        return result.Result.Should().BeOfType<CustomerResponse>().Subject.Id;
    }

    private async Task<Guid> CreateServiceOrderAsync(Guid customerId)
    {
        using var scope = fixture.Services.CreateScope();

        var createVehicleUseCase = scope.ServiceProvider.GetRequiredService<ICreateVehicleUseCase>();
        var vehicleInput = new CreateVehicleInput(Guid.NewGuid(), customerId, TestData.LicensePlate(), "Ford", "Ka", 2020, 2021, "Black");
        var vehicleResult = await createVehicleUseCase.Handle(vehicleInput, CancellationToken.None);
        var vehicleId = vehicleResult.Result.Should().BeOfType<VehicleResponse>().Subject.Id;

        var user = new User(Guid.NewGuid(), TestData.Email(), "Attendant", TestData.ShortString(32), UserRole.Attendant, DateTime.Now, DateTime.Now);
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        await userRepository.AddAsync(user, CancellationToken.None);
        await userRepository.UnitOfWork.CommitAsync(CancellationToken.None);

        var createServiceOrderUseCase = scope.ServiceProvider.GetRequiredService<ICreateServiceOrderUseCase>();
        var createInput = new CreateServiceOrderInput(Guid.NewGuid(), customerId, vehicleId, user.Id, "Engine noise", 12000);
        var createResult = await createServiceOrderUseCase.Handle(createInput, CancellationToken.None);
        return createResult.Result.Should().BeOfType<ServiceOrderResponse>().Subject.Id;
    }


    private async Task<Output> HandleAsync(Guid customerId)
    {
        using var scope = fixture.Services.CreateScope();
        var useCase = scope.ServiceProvider.GetRequiredService<IGetCustomerServiceOrdersUseCase>();
        return await useCase.Handle(new GetCustomerServiceOrdersInput(Guid.NewGuid(), customerId), CancellationToken.None);
    }

    [Fact(DisplayName = "GetCustomerServiceOrdersUseCase >> Should return only the customer's orders >> When other customers also have orders")]
    public async Task Handle_ShouldReturnOnlyCustomerOrders_WhenOtherCustomersAlsoHaveOrders()
    {
        // Arrange
        var customerId = await CreateCustomerAsync();
        var first = await CreateServiceOrderAsync(customerId);
        var second = await CreateServiceOrderAsync(customerId);
        await CreateServiceOrderAsync(await CreateCustomerAsync());

        // Act
        var result = await HandleAsync(customerId);

        // Assert
        result.ErrorMessages.Should().BeEmpty();
        var orders = result.Result.Should().BeAssignableTo<IReadOnlyCollection<ServiceOrderTrackingResponse>>().Subject;
        orders.Select(order => order.Id).Should().BeEquivalentTo([first, second]);
    }

    [Fact(DisplayName = "GetCustomerServiceOrdersUseCase >> Should return an empty list >> When customer has no orders")]
    public async Task Handle_ShouldReturnEmptyList_WhenCustomerHasNoOrders()
    {
        // Arrange
        var customerId = await CreateCustomerAsync();

        // Act
        var result = await HandleAsync(customerId);

        // Assert
        result.ErrorMessages.Should().BeEmpty();
        result.Result.Should().BeAssignableTo<IReadOnlyCollection<ServiceOrderTrackingResponse>>().Which.Should().BeEmpty();
    }
}
