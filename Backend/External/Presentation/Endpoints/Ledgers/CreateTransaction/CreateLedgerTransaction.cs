using Application.Abstractions.Messaging;
using Application.UseCases.Ledgers.Commands.CreateLedgerTransaction;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Ledgers.CreateTransaction;

internal sealed class CreateLedgerTransaction : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(LedgerHttp.TransactionsRoute, HandleAsync)
            .WithTags(Tags.Ledgers)
            .WithSummary("Record a ledger transaction")
            .WithDescription(
                "Creates a transaction and its movement in the ledger atomically. " +
                "Repeating the request records another transaction.")
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();
    }

    private static async Task<IResult> HandleAsync(
        Guid ledgerId,
        CreateLedgerTransactionRequest request,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var command = new CreateLedgerTransactionCommand(
            ledgerId,
            request.Description,
            request.Amount,
            request.OccurredAt,
            request.Type,
            request.CategoryId,
            context.GetRequiredUserId());

        var result = await sender.SendAsync(command, cancellationToken);

        if (result.IsFailure)
        {
            return LedgerHttp.Error(result.Error);
        }

        return Results.Created(LedgerHttp.TransactionPath(ledgerId, result.Value), result.Value);
    }
}
