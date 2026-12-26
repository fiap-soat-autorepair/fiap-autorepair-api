using Fiap.Workshop.Application.Commons;
using Fiap.Workshop.Application.Interfaces.Repositories;
using Fiap.Workshop.Application.Interfaces.UseCases;
using Fiap.Workshop.Application.UseCases.ServiceOrders.GetCustomerServiceOrder.Boundaries;
using Fiap.Workshop.Application.UseCases.ServiceOrders.TrackServiceOrders.Mapper;
using Microsoft.Extensions.Logging;

namespace Fiap.Workshop.Application.UseCases.ServiceOrders.GetCustomerServiceOrder;

public sealed class GetCustomerServiceOrderUseCase(
    IServiceOrderRepository serviceOrderRepository,
    ILogger<GetCustomerServiceOrderUseCase> logger
) : IGetCustomerServiceOrderUseCase
{
    private readonly IServiceOrderRepository _serviceOrderRepository = serviceOrderRepository;
    private readonly ILogger<GetCustomerServiceOrderUseCase> _logger = logger;

    public async Task<Output> Handle(GetCustomerServiceOrderInput input, CancellationToken cancellationToken)
    {
        Output output = new();

        var serviceOrder = await _serviceOrderRepository.GetByIdAsync(input.ServiceOrderId, cancellationToken);
        if (serviceOrder is null)
        {
            _logger.LogWarning(
                "[{CorrelationId}] | Unable to find service order by [{ServiceOrderId}].",
                input.CorrelationId,
                input.ServiceOrderId
            );

            output.AddErrorMessage("Unable to find service order");
            return output;
        }

        if (serviceOrder.CustomerId != input.CustomerId)
        {
            _logger.LogWarning(
                "[{CorrelationId}] | Service order [{ServiceOrderId}] does not belong to customer [{CustomerId}].",
                input.CorrelationId,
                input.ServiceOrderId,
                input.CustomerId
            );

            output.AddErrorMessage("Unable to find service order");
            return output;
        }

        output.AddResult(serviceOrder.MapToTrackingDto());
        return output;
    }
}
