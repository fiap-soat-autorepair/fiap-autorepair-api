using Fiap.Workshop.Application.Commons;
using Fiap.Workshop.Application.DTOs.ServiceOrder;
using Fiap.Workshop.Application.Interfaces.Repositories;
using Fiap.Workshop.Application.Interfaces.UseCases;
using Fiap.Workshop.Application.UseCases.ServiceOrders.GetCustomerServiceOrders.Boundaries;
using Fiap.Workshop.Application.UseCases.ServiceOrders.TrackServiceOrders.Mapper;
using Microsoft.Extensions.Logging;

namespace Fiap.Workshop.Application.UseCases.ServiceOrders.GetCustomerServiceOrders;

public sealed class GetCustomerServiceOrdersUseCase(
    IServiceOrderRepository serviceOrderRepository,
    ILogger<GetCustomerServiceOrdersUseCase> logger
) : IGetCustomerServiceOrdersUseCase
{
    private readonly IServiceOrderRepository _serviceOrderRepository = serviceOrderRepository;
    private readonly ILogger<GetCustomerServiceOrdersUseCase> _logger = logger;

    public async Task<Output> Handle(GetCustomerServiceOrdersInput input, CancellationToken cancellationToken)
    {
        Output output = new();

        var serviceOrders = await _serviceOrderRepository.GetAllByCustomerIdAsync(input.CustomerId, cancellationToken);
        if (serviceOrders.Count == 0)
        {
            _logger.LogWarning(
                "[{CorrelationId}] | Unable to find service orders for customer [{CustomerId}].",
                input.CorrelationId,
                input.CustomerId
            );

            output.AddResult(Array.Empty<ServiceOrderTrackingResponse>());
            return output;
        }

        output.AddResult(serviceOrders.OrderByDescending(serviceOrder => serviceOrder.OpenedAt).MapToDto());
        return output;
    }
}
