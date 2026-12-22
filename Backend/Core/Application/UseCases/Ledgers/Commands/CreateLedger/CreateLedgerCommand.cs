using Application.Abstractions.Messaging;

namespace Application.UseCases.Ledgers.Commands.CreateLedger;

public sealed record CreateLedgerCommand(
    string Name,
    string? Description,
    string Currency,
    Guid ActorId) : ICommand<Guid>;
