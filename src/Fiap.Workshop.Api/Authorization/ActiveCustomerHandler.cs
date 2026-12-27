using System.Security.Claims;
using Fiap.Workshop.Application.Commons;
using Fiap.Workshop.Application.Interfaces.Repositories;
using Microsoft.AspNetCore.Authorization;

namespace Fiap.Workshop.Api.Authorization;

public sealed class ActiveCustomerHandler(
    ICustomerRepository customerRepository,
    ILogger<ActiveCustomerHandler> logger
) : AuthorizationHandler<ActiveCustomerRequirement>
{
    private readonly ICustomerRepository _customerRepository = customerRepository;
    private readonly ILogger<ActiveCustomerHandler> _logger = logger;

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ActiveCustomerRequirement requirement)
    {
        if (!Guid.TryParse(context.User.FindFirstValue(CustomerClaims.CustomerId), out var customerId))
            return;

        var cancellationToken = context.Resource is HttpContext httpContext ? httpContext.RequestAborted : CancellationToken.None;

        var customer = await _customerRepository.GetByIdAsync(customerId, cancellationToken);
        if (customer is null || !customer.IsActive)
        {
            _logger.LogWarning(
                "Access denied to customer [{CustomerId}]: customer not found or inactive.",
                customerId
            );

            return;
        }

        context.Succeed(requirement);
    }
}
