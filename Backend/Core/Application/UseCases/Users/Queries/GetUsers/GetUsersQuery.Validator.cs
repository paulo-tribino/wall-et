using Application.Errors;
using Application.Extensions;
using FluentValidation;

namespace Application.UseCases.Users.Queries.GetUsers;

internal sealed class GetUsersQueryValidator : AbstractValidator<GetUsersQuery>
{
    public GetUsersQueryValidator()
    {
        RuleFor(query => query.ActorId)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);

        RuleFor(query => query.PageSize)
            .ValidPageSize();
    }
}
