using Fiap.Workshop.Domain.Abstractions;

namespace Fiap.Workshop.Domain.Entities;

public class Customer(
    Guid id,
    string name,
    string document,
    string email,
    string phone,
    bool isActive,
    DateTime createdAt,
    DateTime updatedAt
) : AggregateRoot(id, createdAt, updatedAt)
{
    public string Name { get; private set; } = name;
    public string Document { get; private set; } = document;
    public string Email { get; private set; } = email;
    public string Phone { get; private set; } = phone;
    public bool IsActive { get; private set; } = isActive;

    public void UpdateProfile(string name, string email, string phone)
    {
        Name = name;
        Email = email;
        Phone = phone;
        SetUpdatedAt();
    }

    public void Activate()
    {
        IsActive = true;
        SetUpdatedAt();
    }

    public void Deactivate()
    {
        IsActive = false;
        SetUpdatedAt();
    }
}
