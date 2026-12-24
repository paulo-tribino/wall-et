using Application.Abstractions.Messaging;
using Application.UseCases.Ledgers.Commands.DeleteLedgerTransaction;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Ledgers.DeleteTransaction;

internal sealed class DeleteLedgerTransaction : IEndpoint
{
    private const string Description =
        "Owners may delete any transaction in the ledger; Members only those they recorded. The transaction is " +
        "soft-deleted with its movements in every ledger and goal sharing it, which requires rights in every " +
        "affected ledger. Repeating the deletion returns not found.";

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(LedgerHttp.TransactionRoute, HandleAsync)
            .WithTags(Tags.Ledgers)
            .WithSummary("Delete a ledger transaction")
            .WithDescription(Description)
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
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
        var command = new DeleteLedgerTransactionCommand(
            ledgerId,
            transactionId,
            context.GetRequiredUserId());

        var result = await sender.SendAsync(command, cancellationToken);

        if (result.IsFailure)
        {
            return LedgerHttp.Error(result.Error);
        }

        return Results.NoContent();
    }
}
