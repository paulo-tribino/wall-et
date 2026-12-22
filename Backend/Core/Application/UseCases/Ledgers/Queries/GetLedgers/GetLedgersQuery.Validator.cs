using Application.Errors;
using Application.Extensions;
using FluentValidation;

namespace Application.UseCases.Ledgers.Queries.GetLedgers;

internal sealed class GetLedgersQueryValidator : AbstractValidator<GetLedgersQuery>
{
    public GetLedgersQueryValidator()
    {
        RuleFor(query => query.ActorId)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);

        RuleFor(query => query.PageSize)
            .ValidPageSize();
    }
}
