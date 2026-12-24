using Application.Abstractions.Messaging;
using Domain.Enums;

namespace Application.UseCases.Ledgers.Commands.UpdateLedgerTransaction;

public sealed record UpdateLedgerTransactionCommand(
    Guid LedgerId,
    Guid TransactionId,
    string Description,
    decimal Amount,
    DateTime OccurredAt,
    MovementType? Type,
    Guid? CategoryId,
    Guid ActorId) : ICommand;
