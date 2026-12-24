using Domain.Enums;

namespace Application.Dtos;

public sealed record LedgerTransactionDto(
    Guid Id,
    string Description,
    decimal Amount,
    DateTime OccurredAt,
    MovementType Type,
    Guid? CategoryId,
    Guid? CreatedBy);
