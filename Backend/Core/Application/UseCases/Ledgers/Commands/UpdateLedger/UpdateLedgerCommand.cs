using Application.Abstractions.Messaging;

namespace Application.UseCases.Ledgers.Commands.UpdateLedger;

public sealed record UpdateLedgerCommand(
    Guid LedgerId,
    string Name,
    string? Description,
    string Currency,
    Guid ActorId) : ICommand;
