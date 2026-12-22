using Application.Errors;
using Domain.Errors.Ledgers;
using FluentValidation;

namespace Application.UseCases.Ledgers.Commands.ChangeLedgerMemberRole;

internal sealed class ChangeLedgerMemberRoleCommandValidator : AbstractValidator<ChangeLedgerMemberRoleCommand>
{
    public ChangeLedgerMemberRoleCommandValidator()
    {
        RuleFor(command => command.ActorId)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);

        RuleFor(command => command.Role)
            .NotNull().WithMessage(LedgerMemberErrors.InvalidRole.Description)
            .IsInEnum().WithMessage(LedgerMemberErrors.InvalidRole.Description);
    }
}
