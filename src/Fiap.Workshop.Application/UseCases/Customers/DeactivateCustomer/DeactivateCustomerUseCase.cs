using Fiap.Workshop.Application.Commons;
using Fiap.Workshop.Application.Interfaces.Repositories;
using Fiap.Workshop.Application.Interfaces.UseCases;
using Fiap.Workshop.Application.UseCases.Customers.DeactivateCustomer.Boundaries;
using Fiap.Workshop.Application.UseCases.Customers.CreateCustomer.Mapper;
using Microsoft.Extensions.Logging;

namespace Fiap.Workshop.Application.UseCases.Customers.DeactivateCustomer;

public sealed class DeactivateCustomerUseCase(
    ICustomerRepository customerRepository,
    ILogger<DeactivateCustomerUseCase> logger
) : IDeactivateCustomerUseCase
{
    private readonly ICustomerRepository _customerRepository = customerRepository;
    private readonly ILogger<DeactivateCustomerUseCase> _logger = logger;

    public async Task<Output> Handle(DeactivateCustomerInput input, CancellationToken cancellationToken)
    {
        Output output = new();

        var customer = await _customerRepository.GetByIdAsync(input.CustomerId, cancellationToken);
        if (customer is null)
        {
            _logger.LogWarning(
                "[{CorrelationId}] | Unable to find customer by [{CustomerId}].",
                input.CorrelationId,
                input.CustomerId
            );

            output.AddErrorMessage("Unable to find customer");
            return output;
        }

        if (!customer.IsActive)
        {
            _logger.LogWarning(
                "[{CorrelationId}] | Customer [{CustomerId}] is already inactive.",
                input.CorrelationId,
                input.CustomerId
            );

            output.AddMessage("Customer already inactive");
            output.AddResult(customer.MapToDto());
            return output;
        }

        customer.Deactivate();

        _customerRepository.Update(customer);

        var saved = await _customerRepository.UnitOfWork.CommitAsync(cancellationToken);
        if (!saved)
        {
            _logger.LogError(
                "[{CorrelationId}] | Error updating customer with id {CustomerId}.",
                input.CorrelationId,
                input.CustomerId
            );

            output.AddErrorMessage($"Error updating customer with id {input.CustomerId}.");
            return output;
        }

        _logger.LogInformation(
            "[{CorrelationId}] | Customer [{CustomerId}] deactivated by user [{ChangedBy}].",
            input.CorrelationId,
            input.CustomerId,
            input.ChangedBy
        );

        output.AddResult(customer.MapToDto());
        return output;
    }
}
