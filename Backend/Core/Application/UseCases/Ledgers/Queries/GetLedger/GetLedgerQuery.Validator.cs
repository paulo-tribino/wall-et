using Application.Errors;
using FluentValidation;

namespace Application.UseCases.Ledgers.Queries.GetLedger;

internal sealed class GetLedgerQueryValidator : AbstractValidator<GetLedgerQuery>
{
    public GetLedgerQueryValidator()
    {
        RuleFor(query => query.ActorId)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);
    }
}
