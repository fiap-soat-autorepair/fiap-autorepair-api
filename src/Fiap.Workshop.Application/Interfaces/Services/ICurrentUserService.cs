namespace Fiap.Workshop.Application.Interfaces.Services;

public interface ICurrentUserService
{
    Guid UserId { get; }
    Guid CustomerId { get; }
    string Email { get; }
    string Role { get; }
    bool IsAuthenticated { get; }
}
