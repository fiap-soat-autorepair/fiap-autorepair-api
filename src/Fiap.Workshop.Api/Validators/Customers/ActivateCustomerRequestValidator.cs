using Fiap.Workshop.Api.Requests.Customers;
using FluentValidation;

namespace Fiap.Workshop.Api.Validators.Customers;

public sealed class ActivateCustomerRequestValidator : AbstractValidator<ActivateCustomerRequest>
{
    public ActivateCustomerRequestValidator()
    {
        RuleFor(x => x.CorrelationId)
            .NotEmpty();
    }
}
