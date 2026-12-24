using Application.Abstractions.Messaging;
using Domain.Enums;

namespace Application.UseCases.Ledgers.Commands.CreateLedgerTransaction;

public sealed record CreateLedgerTransactionCommand(
    Guid LedgerId,
    string Description,
    decimal Amount,
    DateTime OccurredAt,
    MovementType? Type,
    Guid? CategoryId,
    Guid ActorId) : ICommand<Guid>;
