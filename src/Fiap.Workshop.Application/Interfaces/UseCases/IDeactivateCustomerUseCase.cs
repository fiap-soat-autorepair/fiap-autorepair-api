using Fiap.Workshop.Application.Commons;
using Fiap.Workshop.Application.UseCases.Customers.DeactivateCustomer.Boundaries;

namespace Fiap.Workshop.Application.Interfaces.UseCases;

public interface IDeactivateCustomerUseCase
{
    Task<Output> Handle(DeactivateCustomerInput input, CancellationToken cancellationToken);
}
