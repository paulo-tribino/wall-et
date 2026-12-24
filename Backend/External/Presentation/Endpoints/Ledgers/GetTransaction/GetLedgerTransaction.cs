using Application.Abstractions.Messaging;
using Application.Dtos;
using Application.UseCases.Ledgers.Queries.GetLedgerTransaction;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Ledgers.GetTransaction;

internal sealed class GetLedgerTransaction : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(LedgerHttp.TransactionRoute, HandleAsync)
            .WithTags(Tags.Ledgers)
            .WithSummary("Get a ledger transaction")
            .Produces<LedgerTransactionDto>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();
    }

    private static async Task<IResult> HandleAsync(
        Guid ledgerId,
        Guid transactionId,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var query = new GetLedgerTransactionQuery(
            ledgerId,
            transactionId,
            context.GetRequiredUserId());

        var result = await sender.SendAsync(query, cancellationToken);

        if (result.IsFailure)
        {
            return LedgerHttp.Error(result.Error);
        }

        return Results.Ok(result.Value);
    }
}
