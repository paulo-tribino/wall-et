using Application.Errors;
using FluentValidation;

namespace Application.UseCases.Ledgers.Commands.UpdateLedger;

internal sealed class UpdateLedgerCommandValidator : AbstractValidator<UpdateLedgerCommand>
{
    public UpdateLedgerCommandValidator()
    {
        RuleFor(command => command.ActorId)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);
    }
}
