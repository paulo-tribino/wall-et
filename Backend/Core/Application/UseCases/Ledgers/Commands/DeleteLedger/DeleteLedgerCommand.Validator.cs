using Application.Errors;
using FluentValidation;

namespace Application.UseCases.Ledgers.Commands.DeleteLedger;

internal sealed class DeleteLedgerCommandValidator : AbstractValidator<DeleteLedgerCommand>
{
    public DeleteLedgerCommandValidator()
    {
        RuleFor(command => command.ActorId)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);
    }
}
