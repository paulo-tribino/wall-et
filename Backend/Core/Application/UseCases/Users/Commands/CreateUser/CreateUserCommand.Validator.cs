using Application.Errors;
using Application.Extensions;
using Domain.Constants;
using FluentValidation;

namespace Application.UseCases.Users.Commands.CreateUser;

internal sealed class CreateUserCommandValidator : AbstractValidator<CreateUserCommand>
{
    public CreateUserCommandValidator()
    {
        RuleFor(command => command.name)
            .NotEmpty().WithMessage(UserValidationErrors.NameRequired.Description)
            .WithoutNullCharacter();

        RuleFor(command => command.username)
            .NotEmpty().WithMessage(UserValidationErrors.UsernameRequired.Description)
            .WithoutNullCharacter();

        RuleFor(command => command.email)
            .NotEmpty().WithMessage(UserValidationErrors.EmailRequired.Description)
            .EmailAddress().WithMessage(UserValidationErrors.EmailInvalid.Description)
            .WithoutNullCharacter();

        RuleFor(command => command.password)
            .NotEmpty().WithMessage(UserValidationErrors.PasswordRequired.Description)
            .MinimumLength(UserFieldLengths.MinimumPassword).WithMessage(UserValidationErrors.PasswordTooShort.Description);
    }
}
