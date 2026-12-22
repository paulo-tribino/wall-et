using Application.Abstractions.Messaging;
using Domain.Enums;

namespace Application.UseCases.Ledgers.Commands.ChangeLedgerMemberRole;

public sealed record ChangeLedgerMemberRoleCommand(
    Guid LedgerId,
    Guid MemberId,
    LedgerRole? Role,
    Guid ActorId) : ICommand;
