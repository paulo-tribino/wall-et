using Application.Errors;
using FluentValidation;

namespace Application.UseCases.Ledgers.Commands.RemoveLedgerMember;

internal sealed class RemoveLedgerMemberCommandValidator : AbstractValidator<RemoveLedgerMemberCommand>
{
    public RemoveLedgerMemberCommandValidator()
    {
        RuleFor(command => command.ActorId)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);
    }
}
