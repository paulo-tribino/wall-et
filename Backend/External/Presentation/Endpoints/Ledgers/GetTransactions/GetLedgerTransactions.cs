using Application.Abstractions.Messaging;
using Application.Dtos;
using Application.Dtos.Base;
using Application.UseCases.Ledgers.Queries.GetLedgerTransactions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Ledgers.GetTransactions;

internal sealed class GetLedgerTransactions : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(LedgerHttp.TransactionsRoute, HandleAsync)
            .WithTags(Tags.Ledgers)
            .WithSummary("List ledger transactions")
            .WithDescription(
                "Returns items ordered by date, newest first, then by ID descending. " +
                "Pass nextCursor as cursor to get the next page. " +
                "pageSize defaults to 20 and accepts 1 through 100.")
            .Produces<CursorPage<LedgerTransactionDto>>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();
    }

    private static async Task<IResult> HandleAsync(
        Guid ledgerId,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken,
        [FromQuery] int? pageSize,
        [FromQuery] Guid? cursor)
    {
        var query = new GetLedgerTransactionsQuery(
            ledgerId,
            context.GetRequiredUserId(),
            pageSize ?? CursorPaging.DefaultPageSize,
            cursor);

        var result = await sender.SendAsync(query, cancellationToken);

        if (result.IsFailure)
        {
            return LedgerHttp.Error(result.Error);
        }

        return Results.Ok(result.Value);
    }
}
