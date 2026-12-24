using Application.Errors;
using Application.Extensions;
using Domain.Errors.Ledgers;
using FluentValidation;

namespace Application.UseCases.Ledgers.Commands.UpdateLedgerTransaction;

internal sealed class UpdateLedgerTransactionCommandValidator : AbstractValidator<UpdateLedgerTransactionCommand>
{
    public UpdateLedgerTransactionCommandValidator()
    {
        RuleFor(command => command.ActorId)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);

        RuleFor(command => command.Description)
            .WithoutNullCharacter();

        RuleFor(command => command.Type)
            .NotNull().WithMessage(LedgerMovementErrors.InvalidType.Description)
            .IsInEnum().WithMessage(LedgerMovementErrors.InvalidType.Description);

        RuleFor(command => command.OccurredAt)
            .StorableDate();
    }
}
