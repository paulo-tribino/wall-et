using Application.Errors;
using Application.Extensions;
using FluentValidation;

namespace Application.UseCases.Ledgers.Commands.CreateLedger;

internal sealed class CreateLedgerCommandValidator : AbstractValidator<CreateLedgerCommand>
{
    public CreateLedgerCommandValidator()
    {
        RuleFor(command => command.ActorId)
            .NotEmpty().WithMessage(ValidationErrors.ActorIdRequired.Description);

        RuleFor(command => command.Name)
            .WithoutNullCharacter();

        RuleFor(command => command.Description)
            .WithoutNullCharacter();
    }
}
