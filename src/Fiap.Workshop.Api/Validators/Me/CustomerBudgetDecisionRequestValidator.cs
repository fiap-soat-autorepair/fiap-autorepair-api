using Fiap.Workshop.Api.Requests.Me;
using FluentValidation;

namespace Fiap.Workshop.Api.Validators.Me;

public sealed class CustomerBudgetDecisionRequestValidator : AbstractValidator<CustomerBudgetDecisionRequest>
{
    public CustomerBudgetDecisionRequestValidator()
    {
        RuleFor(request => request.CorrelationId)
            .NotEmpty();

        RuleFor(request => request.Decision)
            .NotNull()
            .IsInEnum();
    }
}
