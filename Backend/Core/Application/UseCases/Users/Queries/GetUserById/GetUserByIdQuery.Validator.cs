using Application.Errors;
using FluentValidation;

namespace Application.UseCases.Users.Queries.GetUserById;

internal sealed class GetUserByIdQueryValidator : AbstractValidator<GetUserByIdQuery>
{
    public GetUserByIdQueryValidator()
    {
        RuleFor(query => query.ActorId)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);

        RuleFor(query => query.userId)
            .NotEmpty().WithMessage(UserValidationErrors.UserIdRequired.Description);
    }
}
