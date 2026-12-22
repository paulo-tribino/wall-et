using Application.Errors;
using FluentValidation;

namespace Application.UseCases.Users.Commands.UpdateUserProfile;

internal sealed class UpdateUserProfileCommandValidator : AbstractValidator<UpdateUserProfileCommand>
{
    public UpdateUserProfileCommandValidator()
    {
        RuleFor(command => command.userId)
            .NotEmpty().WithMessage(UserValidationErrors.UserIdRequired.Description);

        RuleFor(command => command.updatedBy)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);

        RuleFor(command => command.name)
            .NotEmpty().WithMessage(UserValidationErrors.NameRequired.Description);

        RuleFor(command => command.username)
            .NotEmpty().WithMessage(UserValidationErrors.UsernameRequired.Description);

        RuleFor(command => command.email)
            .NotEmpty().WithMessage(UserValidationErrors.EmailRequired.Description)
            .EmailAddress().WithMessage(UserValidationErrors.EmailInvalid.Description);
    }
}
