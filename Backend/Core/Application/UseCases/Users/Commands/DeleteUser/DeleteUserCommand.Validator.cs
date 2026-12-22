using Application.Errors;
using FluentValidation;

namespace Application.UseCases.Users.Commands.DeleteUser;

internal sealed class DeleteUserCommandValidator : AbstractValidator<DeleteUserCommand>
{
    public DeleteUserCommandValidator()
    {
        RuleFor(command => command.userId)
            .NotEmpty().WithMessage(UserValidationErrors.UserIdRequired.Description);

        RuleFor(command => command.deletedBy)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);
    }
}
