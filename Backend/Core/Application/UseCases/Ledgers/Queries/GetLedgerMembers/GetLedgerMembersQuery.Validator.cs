using Application.Errors;
using Application.Extensions;
using FluentValidation;

namespace Application.UseCases.Ledgers.Queries.GetLedgerMembers;

internal sealed class GetLedgerMembersQueryValidator : AbstractValidator<GetLedgerMembersQuery>
{
    public GetLedgerMembersQueryValidator()
    {
        RuleFor(query => query.ActorId)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);

        RuleFor(query => query.PageSize)
            .ValidPageSize();
    }
}
