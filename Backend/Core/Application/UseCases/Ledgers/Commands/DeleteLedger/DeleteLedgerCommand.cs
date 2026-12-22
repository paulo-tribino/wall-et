using Application.Abstractions.Messaging;

namespace Application.UseCases.Ledgers.Commands.DeleteLedger;

public sealed record DeleteLedgerCommand(Guid LedgerId, Guid ActorId) : ICommand;
