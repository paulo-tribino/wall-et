using Application.Abstractions.Messaging;

namespace Application.UseCases.Ledgers.Commands.RemoveLedgerMember;

public sealed record RemoveLedgerMemberCommand(
    Guid LedgerId,
    Guid MemberId,
    Guid ActorId) : ICommand;
