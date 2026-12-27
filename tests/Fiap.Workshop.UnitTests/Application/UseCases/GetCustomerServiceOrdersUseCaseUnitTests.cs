using AutoFixture;
using Fiap.Workshop.Application.DTOs.ServiceOrder;
using Fiap.Workshop.Application.Interfaces.Repositories;
using Fiap.Workshop.Application.UseCases.ServiceOrders.GetCustomerServiceOrders;
using Fiap.Workshop.Application.UseCases.ServiceOrders.GetCustomerServiceOrders.Boundaries;
using Fiap.Workshop.Domain.Entities;
using Fiap.Workshop.UnitTests.Common;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Fiap.Workshop.UnitTests.Application.UseCases;

public class GetCustomerServiceOrdersUseCaseUnitTests : LoggerTestBase<GetCustomerServiceOrdersUseCase>
{
    private readonly Mock<IServiceOrderRepository> _serviceOrderRepositoryMock = new();
    private readonly Fixture _fixture = new();
    private readonly GetCustomerServiceOrdersUseCase _useCase;

    public GetCustomerServiceOrdersUseCaseUnitTests()
    {
        _useCase = new(
            _serviceOrderRepositoryMock.Object,
            LoggerMock.Object
        );
    }

    private static ServiceOrder CreateServiceOrder(Guid customerId, DateTime openedAt) => new(
        Guid.NewGuid(),
        customerId,
        Guid.NewGuid(),
        Guid.NewGuid(),
        "Engine noise",
        12000,
        openedAt,
        openedAt,
        openedAt
    );

    [Fact(DisplayName = "Handle >> Should Success >> When customer has service orders, newest first")]
    public async Task Handle_ShouldSuccess_WhenCustomerHasServiceOrders()
    {
        // Arrange
        var input = new GetCustomerServiceOrdersInput(_fixture.Create<Guid>(), _fixture.Create<Guid>());
        var older = CreateServiceOrder(input.CustomerId, DateTime.Now.AddDays(-10));
        var newer = CreateServiceOrder(input.CustomerId, DateTime.Now.AddDays(-1));

        _serviceOrderRepositoryMock.Setup(x => x.GetAllByCustomerIdAsync(input.CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([older, newer]);

        // Act
        var result = await _useCase.Handle(input, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.ErrorMessages.Should().BeEmpty();
        var response = result.Result.Should().BeAssignableTo<IReadOnlyCollection<ServiceOrderTrackingResponse>>().Which;
        response.Select(serviceOrder => serviceOrder.Id).Should().ContainInOrder(newer.Id, older.Id);
    }

    [Fact(DisplayName = "Handle >> Should return empty >> When customer has no service orders")]
    public async Task Handle_ShouldReturnEmpty_WhenCustomerHasNoServiceOrders()
    {
        // Arrange
        var input = new GetCustomerServiceOrdersInput(_fixture.Create<Guid>(), _fixture.Create<Guid>());

        _serviceOrderRepositoryMock.Setup(x => x.GetAllByCustomerIdAsync(input.CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

        // Act
        var result = await _useCase.Handle(input, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
        result.Result.Should().BeAssignableTo<IReadOnlyCollection<ServiceOrderTrackingResponse>>().Which.Should().BeEmpty();
        VerifyLog(
            LogLevel.Warning,
            $"[{input.CorrelationId}] | Unable to find service orders for customer [{input.CustomerId}].",
            Times.Once()
        );
    }
}
