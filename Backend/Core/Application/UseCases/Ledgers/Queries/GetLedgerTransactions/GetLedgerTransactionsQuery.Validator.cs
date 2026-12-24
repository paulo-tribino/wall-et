using Application.Errors;
using Application.Extensions;
using FluentValidation;

namespace Application.UseCases.Ledgers.Queries.GetLedgerTransactions;

internal sealed class GetLedgerTransactionsQueryValidator : AbstractValidator<GetLedgerTransactionsQuery>
{
    public GetLedgerTransactionsQueryValidator()
    {
        RuleFor(query => query.ActorId)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);

        RuleFor(query => query.PageSize)
            .ValidPageSize();
    }
}
