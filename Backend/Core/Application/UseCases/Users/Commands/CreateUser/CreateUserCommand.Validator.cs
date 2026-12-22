using Application.Errors;
using Domain.Constants;
using FluentValidation;

namespace Application.UseCases.Users.Commands.CreateUser;

internal sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(command => command.name)
            .NotEmpty().WithMessage(UserValidationErrors.NameRequired.Description);

        RuleFor(command => command.username)
            .NotEmpty().WithMessage(UserValidationErrors.UsernameRequired.Description);

        RuleFor(command => command.email)
            .NotEmpty().WithMessage(UserValidationErrors.EmailRequired.Description)
            .EmailAddress().WithMessage(UserValidationErrors.EmailInvalid.Description);

        RuleFor(command => command.password)
            .NotEmpty().WithMessage(UserValidationErrors.PasswordRequired.Description)
            .MinimumLength(UserFieldLengths.MinimumPassword).WithMessage(UserValidationErrors.PasswordTooShort.Description);
    }
}
