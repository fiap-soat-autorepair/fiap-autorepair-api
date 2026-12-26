using Fiap.Workshop.Application.Commons;
using Fiap.Workshop.Application.UseCases.Customers.ActivateCustomer.Boundaries;

namespace Fiap.Workshop.Application.Interfaces.UseCases;

public interface IActivateCustomerUseCase
{
    Task<Output> Handle(ActivateCustomerInput input, CancellationToken cancellationToken);
}
