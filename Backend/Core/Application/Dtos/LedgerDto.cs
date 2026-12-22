using Domain.Enums;

namespace Application.Dtos;

public sealed record LedgerDto(
    Guid Id,
    string Name,
    string? Description,
    string Currency,
    LedgerRole Role);
