using Domain.Enums;

namespace Presentation.Endpoints.Ledgers.UpdateTransaction;

internal sealed record UpdateLedgerTransactionRequest(
    string Description,
    decimal Amount,
    DateTime OccurredAt,
    MovementType? Type,
    Guid? CategoryId);
