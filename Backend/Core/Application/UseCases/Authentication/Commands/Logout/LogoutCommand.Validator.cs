using FluentValidation;

namespace Application.UseCases.Authentication.Commands.Logout;

internal sealed class LogoutCommandValidator : AbstractValidator<LogoutCommand>
{
    public LogoutCommandValidator()
    {
        RuleFor(command => command.refreshToken)
            .NotEmpty();
    }
}
