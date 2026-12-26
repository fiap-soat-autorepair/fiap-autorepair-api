using Fiap.Workshop.Api.Requests.Customers;
using FluentValidation;

namespace Fiap.Workshop.Api.Validators.Customers;

public sealed class DeactivateCustomerRequestValidator : AbstractValidator<DeactivateCustomerRequest>
{
    public DeactivateCustomerRequestValidator()
    {
        RuleFor(x => x.CorrelationId)
            .NotEmpty();
    }
}
