using Application.Abstractions.Messaging;
using Application.UseCases.Ledgers.Commands.UpdateLedgerTransaction;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Ledgers.UpdateTransaction;

internal sealed class UpdateLedgerTransaction : IEndpoint
{
    private const string Description =
        "Owners may update any transaction in the ledger; Members only those they recorded. Description, amount, " +
        "and date changes apply to every ledger and goal sharing the transaction, and changing the type inverts " +
        "all its other movements; these changes require rights in every affected ledger. The category applies only " +
        "to this ledger, and omitting it clears it.";

    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(LedgerHttp.TransactionRoute, HandleAsync)
            .WithTags(Tags.Ledgers)
            .WithSummary("Update a ledger transaction")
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
        UpdateLedgerTransactionRequest request,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var command = new UpdateLedgerTransactionCommand(
            ledgerId,
            transactionId,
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

        return Results.NoContent();
    }
}
