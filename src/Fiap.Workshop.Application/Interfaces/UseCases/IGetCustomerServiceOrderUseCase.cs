using Fiap.Workshop.Application.Commons;
using Fiap.Workshop.Application.UseCases.ServiceOrders.GetCustomerServiceOrder.Boundaries;

namespace Fiap.Workshop.Application.Interfaces.UseCases;

public interface IGetCustomerServiceOrderUseCase
{
    Task<Output> Handle(GetCustomerServiceOrderInput input, CancellationToken cancellationToken);
}
