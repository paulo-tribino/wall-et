using Application.Errors;
using Domain.Constants;
using FluentValidation;

namespace Application.UseCases.Users.Commands.UpdateUserPassword;

internal sealed class UpdateUserPasswordCommandValidator : AbstractValidator<UpdateUserPasswordCommand>
{
    public UpdateUserPasswordCommandValidator()
    {
        RuleFor(command => command.userId)
            .NotEmpty().WithMessage(UserValidationErrors.UserIdRequired.Description);

        RuleFor(command => command.currentPassword)
            .NotEmpty().WithMessage(UserValidationErrors.CurrentPasswordRequired.Description);

        RuleFor(command => command.newPassword)
            .NotEmpty().WithMessage(UserValidationErrors.NewPasswordRequired.Description)
            .MinimumLength(UserFieldLengths.MinimumPassword).WithMessage(UserValidationErrors.NewPasswordTooShort.Description);
    }
}
