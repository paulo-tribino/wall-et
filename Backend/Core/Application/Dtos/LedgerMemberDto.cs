using Domain.Enums;

namespace Application.Dtos;

public sealed record LedgerMemberDto(
    Guid Id,
    Guid UserId,
    LedgerRole Role,
    DateTime CreatedAt);
