using AutoFixture;
using Fiap.Workshop.Domain.Entities;
using Xunit;

namespace Fiap.Workshop.UnitTests.Domain;

public class CustomerUnitTests
{
    private readonly Fixture _fixture = new();

    private Customer CreateCustomer(bool isActive) => new(
        Guid.NewGuid(),
        _fixture.Create<string>(),
        _fixture.Create<string>(),
        _fixture.Create<string>(),
        _fixture.Create<string>(),
        isActive,
        DateTime.Now.AddDays(-1),
        DateTime.Now.AddDays(-1)
    );

    [Fact(DisplayName = "Customer >> Should be created >> When all required properties are provided")]
    public void Customer_ShouldBeCreated_WhenAllRequiredPropertiesAreProvided()
    {
        // Arrange
        var id = Guid.NewGuid();
        var name = _fixture.Create<string>();
        var document = _fixture.Create<string>();
        var email = _fixture.Create<string>();
        var phone = _fixture.Create<string>();
        var createdAt = DateTime.Now;
        var updatedAt = DateTime.Now;

        // Act
        var customer = new Customer(
            id,
            name,
            document,
            email,
            phone,
            true,
            createdAt,
            updatedAt
        );

        // Assert
        Assert.Equal(id, customer.Id);
        Assert.Equal(name, customer.Name);
        Assert.Equal(document, customer.Document);
        Assert.Equal(email, customer.Email);
        Assert.Equal(phone, customer.Phone);
        Assert.True(customer.IsActive);
        Assert.Equal(createdAt, customer.CreatedAt);
        Assert.Equal(updatedAt, customer.UpdatedAt);
    }

    [Fact(DisplayName = "Customer >> Should update profile >> When UpdateProfile is called")]
    public void Customer_ShouldUpdateProfile_WhenUpdateProfileIsCalled()
    {
        // Arrange
        var customer = CreateCustomer(true);

        var document = customer.Document;
        var newName = _fixture.Create<string>();
        var newEmail = _fixture.Create<string>();
        var newPhone = _fixture.Create<string>();
        var before = DateTime.Now;

        // Act
        customer.UpdateProfile(newName, newEmail, newPhone);

        // Assert
        Assert.Equal(newName, customer.Name);
        Assert.Equal(newEmail, customer.Email);
        Assert.Equal(newPhone, customer.Phone);
        Assert.Equal(document, customer.Document);
        Assert.True(customer.IsActive);
        Assert.InRange(customer.UpdatedAt, before, DateTime.Now);
    }

    [Fact(DisplayName = "Customer >> Should deactivate >> When Deactivate is called")]
    public void Customer_ShouldDeactivate_WhenDeactivateIsCalled()
    {
        // Arrange
        var customer = CreateCustomer(true);
        var before = DateTime.Now;

        // Act
        customer.Deactivate();

        // Assert
        Assert.False(customer.IsActive);
        Assert.InRange(customer.UpdatedAt, before, DateTime.Now);
    }

    [Fact(DisplayName = "Customer >> Should activate >> When Activate is called")]
    public void Customer_ShouldActivate_WhenActivateIsCalled()
    {
        // Arrange
        var customer = CreateCustomer(false);
        var before = DateTime.Now;

        // Act
        customer.Activate();

        // Assert
        Assert.True(customer.IsActive);
        Assert.InRange(customer.UpdatedAt, before, DateTime.Now);
    }
}
