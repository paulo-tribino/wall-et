using Application.Errors;
using FluentValidation;

namespace Application.UseCases.Ledgers.Commands.DeleteLedgerTransaction;

internal sealed class DeleteLedgerTransactionCommandValidator : AbstractValidator<DeleteLedgerTransactionCommand>
{
    public DeleteLedgerTransactionCommandValidator()
    {
        RuleFor(command => command.ActorId)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);
    }
}
