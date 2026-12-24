using Application.Abstractions.Messaging;

namespace Application.UseCases.Ledgers.Commands.DeleteLedgerTransaction;

public sealed record DeleteLedgerTransactionCommand(
    Guid LedgerId,
    Guid TransactionId,
    Guid ActorId) : ICommand;
