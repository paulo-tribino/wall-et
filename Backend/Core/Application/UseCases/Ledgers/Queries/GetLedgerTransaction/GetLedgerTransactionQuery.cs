using Application.Abstractions.Messaging;
using Application.Dtos;

namespace Application.UseCases.Ledgers.Queries.GetLedgerTransaction;

public sealed record GetLedgerTransactionQuery(
    Guid LedgerId,
    Guid TransactionId,
    Guid ActorId) : IQuery<LedgerTransactionDto>;
