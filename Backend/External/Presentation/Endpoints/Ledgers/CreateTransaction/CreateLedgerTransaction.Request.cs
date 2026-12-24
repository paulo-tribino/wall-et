using Domain.Enums;

namespace Presentation.Endpoints.Ledgers.CreateTransaction;

internal sealed record CreateLedgerTransactionRequest(
    string Description,
    decimal Amount,
    DateTime OccurredAt,
    MovementType? Type,
    Guid? CategoryId);
