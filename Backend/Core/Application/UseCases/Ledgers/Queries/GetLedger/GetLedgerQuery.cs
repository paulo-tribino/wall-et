using Application.Abstractions.Messaging;
using Application.Dtos;

namespace Application.UseCases.Ledgers.Queries.GetLedger;

public sealed record GetLedgerQuery(Guid LedgerId, Guid ActorId) : IQuery<LedgerDto>;
