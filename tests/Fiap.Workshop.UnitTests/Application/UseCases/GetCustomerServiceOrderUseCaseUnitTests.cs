using AutoFixture;
using Fiap.Workshop.Application.DTOs.ServiceOrder;
using Fiap.Workshop.Application.Interfaces.Repositories;
using Fiap.Workshop.Application.UseCases.ServiceOrders.GetCustomerServiceOrder;
using Fiap.Workshop.Application.UseCases.ServiceOrders.GetCustomerServiceOrder.Boundaries;
using Fiap.Workshop.Domain.Entities;
using Fiap.Workshop.UnitTests.Common;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Fiap.Workshop.UnitTests.Application.UseCases;

public class GetCustomerServiceOrderUseCaseUnitTests : LoggerTestBase<GetCustomerServiceOrderUseCase>
{
    private readonly Mock<IServiceOrderRepository> _serviceOrderRepositoryMock = new();
    private readonly Fixture _fixture = new();
    private readonly GetCustomerServiceOrderUseCase _useCase;

    public GetCustomerServiceOrderUseCaseUnitTests()
    {
        _useCase = new(
            _serviceOrderRepositoryMock.Object,
            LoggerMock.Object
        );
    }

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

    [Fact(DisplayName = "Handle >> Should Success >> When service order belongs to the customer")]
    public async Task Handle_ShouldSuccess_WhenServiceOrderBelongsToCustomer()
    {
        // Arrange
        var customerId = _fixture.Create<Guid>();
        var serviceOrder = CreateServiceOrder(customerId);
        var input = new GetCustomerServiceOrderInput(_fixture.Create<Guid>(), customerId, serviceOrder.Id);

        _serviceOrderRepositoryMock.Setup(x => x.GetByIdAsync(input.ServiceOrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(serviceOrder);

        // Act
        var result = await _useCase.Handle(input, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.ErrorMessages.Should().BeEmpty();
        var response = result.Result.Should().BeOfType<ServiceOrderTrackingResponse>().Which;
        response.Id.Should().Be(serviceOrder.Id);
        response.Status.Should().Be(serviceOrder.Status.ToString());
    }

    [Fact(DisplayName = "Handle >> Should Fail >> When service order does not exist")]
    public async Task Handle_ShouldFail_WhenServiceOrderDoesNotExist()
    {
        // Arrange
        var input = new GetCustomerServiceOrderInput(_fixture.Create<Guid>(), _fixture.Create<Guid>(), _fixture.Create<Guid>());

        _serviceOrderRepositoryMock.Setup(x => x.GetByIdAsync(input.ServiceOrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(default(ServiceOrder));

        // Act
        var result = await _useCase.Handle(input, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.ErrorMessages.Should().ContainSingle().Which.Should().Be("Unable to find service order");
        result.Result.Should().BeNull();
        VerifyLog(
            LogLevel.Warning,
            $"[{input.CorrelationId}] | Unable to find service order by [{input.ServiceOrderId}].",
            Times.Once()
        );
    }

    [Fact(DisplayName = "Handle >> Should Fail >> When service order belongs to another customer")]
    public async Task Handle_ShouldFail_WhenServiceOrderBelongsToAnotherCustomer()
    {
        // Arrange
        var serviceOrder = CreateServiceOrder(_fixture.Create<Guid>());
        var input = new GetCustomerServiceOrderInput(_fixture.Create<Guid>(), _fixture.Create<Guid>(), serviceOrder.Id);

        _serviceOrderRepositoryMock.Setup(x => x.GetByIdAsync(input.ServiceOrderId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(serviceOrder);

        // Act
        var result = await _useCase.Handle(input, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.ErrorMessages.Should().ContainSingle().Which.Should().Be("Unable to find service order");
        result.Result.Should().BeNull();
        VerifyLog(
            LogLevel.Warning,
            $"[{input.CorrelationId}] | Service order [{input.ServiceOrderId}] does not belong to customer [{input.CustomerId}].",
            Times.Once()
        );
    }
}
