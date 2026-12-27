using AutoFixture;
using Fiap.Workshop.Application.DTOs.Customer;
using Fiap.Workshop.Application.Interfaces.Repositories;
using Fiap.Workshop.Application.UseCases.Customers.DeactivateCustomer;
using Fiap.Workshop.Application.UseCases.Customers.DeactivateCustomer.Boundaries;
using Fiap.Workshop.Domain.Entities;
using Fiap.Workshop.UnitTests.Common;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace Fiap.Workshop.UnitTests.Application.UseCases;

public class DeactivateCustomerUseCaseUnitTests : LoggerTestBase<DeactivateCustomerUseCase>
{
    private readonly Mock<ICustomerRepository> _customerRepositoryMock = new();
    private readonly Fixture _fixture = new();
    private readonly DeactivateCustomerUseCase _useCase;

    public DeactivateCustomerUseCaseUnitTests()
    {
        _useCase = new(
            _customerRepositoryMock.Object,
            LoggerMock.Object
        );
    }

    private DeactivateCustomerInput CreateInput(Guid customerId) => new(
        _fixture.Create<Guid>(),
        customerId,
        _fixture.Create<Guid>()
    );

    private static Customer CreateCustomer(Guid id, bool isActive) => new(
        id,
        "Jane Doe",
        "11144477735",
        "jane@example.com",
        "11999999999",
        isActive,
        DateTime.Now,
        DateTime.Now
    );

    [Fact(DisplayName = "Handle >> Should Success >> When customer is active")]
    public async Task Handle_ShouldSuccess_WhenCustomerExists()
    {
        // Arrange
        var customer = CreateCustomer(_fixture.Create<Guid>(), true);
        var input = CreateInput(customer.Id);

        _customerRepositoryMock.Setup(x => x.GetByIdAsync(input.CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);

        _customerRepositoryMock.Setup(x => x.UnitOfWork.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        // Act
        var result = await _useCase.Handle(input, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.ErrorMessages.Should().BeEmpty();
        result.Messages.Should().BeEmpty();
        var response = result.Result.Should().BeOfType<CustomerResponse>().Which;
        response.Id.Should().Be(customer.Id);
        response.IsActive.Should().Be(false);
        customer.IsActive.Should().Be(false);

        _customerRepositoryMock.Verify(x => x.Update(customer), Times.Once());
        _customerRepositoryMock.Verify(x => x.UnitOfWork.CommitAsync(It.IsAny<CancellationToken>()), Times.Once());
        VerifyLog(
            LogLevel.Information,
            $"[{input.CorrelationId}] | Customer [{input.CustomerId}] deactivated by user [{input.ChangedBy}].",
            Times.Once()
        );
    }

    [Fact(DisplayName = "Handle >> Should succeed without changes >> When customer is already inactive")]
    public async Task Handle_ShouldSucceedWithoutChanges_WhenCustomerIsAlreadyInactive()
    {
        // Arrange
        var customer = CreateCustomer(_fixture.Create<Guid>(), false);
        var updatedAt = customer.UpdatedAt;
        var input = CreateInput(customer.Id);

        _customerRepositoryMock.Setup(x => x.GetByIdAsync(input.CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);

        // Act
        var result = await _useCase.Handle(input, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.IsValid.Should().BeTrue();
        result.ErrorMessages.Should().BeEmpty();
        result.Messages.Should().ContainSingle().Which.Should().Be("Customer already inactive");
        result.Result.Should().BeOfType<CustomerResponse>().Which.IsActive.Should().Be(false);
        customer.UpdatedAt.Should().Be(updatedAt);

        _customerRepositoryMock.Verify(x => x.Update(It.IsAny<Customer>()), Times.Never());
        _customerRepositoryMock.Verify(x => x.UnitOfWork.CommitAsync(It.IsAny<CancellationToken>()), Times.Never());
        VerifyLog(
            LogLevel.Warning,
            $"[{input.CorrelationId}] | Customer [{input.CustomerId}] is already inactive.",
            Times.Once()
        );
    }

    [Fact(DisplayName = "Handle >> Should Fail >> When customer does not exist")]
    public async Task Handle_ShouldFail_WhenCustomerDoesNotExist()
    {
        // Arrange
        var input = CreateInput(_fixture.Create<Guid>());

        _customerRepositoryMock.Setup(x => x.GetByIdAsync(input.CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(default(Customer));

        // Act
        var result = await _useCase.Handle(input, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.ErrorMessages.Should().ContainSingle().Which.Should().Be("Unable to find customer");
        result.Result.Should().BeNull();

        _customerRepositoryMock.Verify(x => x.Update(It.IsAny<Customer>()), Times.Never());
        VerifyLog(
            LogLevel.Warning,
            $"[{input.CorrelationId}] | Unable to find customer by [{input.CustomerId}].",
            Times.Once()
        );
    }

    [Fact(DisplayName = "Handle >> Should Fail >> When error updating customer")]
    public async Task Handle_ShouldFail_WhenErrorUpdatingCustomer()
    {
        // Arrange
        var customer = CreateCustomer(_fixture.Create<Guid>(), true);
        var input = CreateInput(customer.Id);

        _customerRepositoryMock.Setup(x => x.GetByIdAsync(input.CustomerId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(customer);

        _customerRepositoryMock.Setup(x => x.UnitOfWork.CommitAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Act
        var result = await _useCase.Handle(input, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.ErrorMessages.Should().ContainSingle().Which.Should().Be($"Error updating customer with id {input.CustomerId}.");
        result.Result.Should().BeNull();
        VerifyLog(
            LogLevel.Error,
            $"[{input.CorrelationId}] | Error updating customer with id {input.CustomerId}.",
            Times.Once()
        );
        VerifyLog(
            LogLevel.Information,
            $"[{input.CorrelationId}] | Customer [{input.CustomerId}] deactivated by user [{input.ChangedBy}].",
            Times.Never()
        );
    }
}
