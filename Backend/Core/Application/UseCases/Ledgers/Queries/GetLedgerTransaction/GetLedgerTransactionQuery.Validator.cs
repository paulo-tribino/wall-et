using Application.Errors;
using FluentValidation;

namespace Application.UseCases.Ledgers.Queries.GetLedgerTransaction;

internal sealed class GetLedgerTransactionQueryValidator : AbstractValidator<GetLedgerTransactionQuery>
{
    public GetLedgerTransactionQueryValidator()
    {
        RuleFor(query => query.ActorId)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);
    }
}
