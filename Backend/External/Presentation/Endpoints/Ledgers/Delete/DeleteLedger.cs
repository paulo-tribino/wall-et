using Application.Abstractions.Messaging;
using Application.UseCases.Ledgers.Commands.DeleteLedger;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Ledgers.Delete;

internal sealed class DeleteLedger : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(LedgerHttp.LedgerRoute, HandleAsync)
            .WithTags(Tags.Ledgers)
            .WithSummary("Delete a ledger")
            .WithDescription("Owners may soft-delete a ledger while retaining financial history.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();
    }

    private static async Task<IResult> HandleAsync(
        Guid ledgerId,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var command = new DeleteLedgerCommand(ledgerId, context.GetRequiredUserId());

        var result = await sender.SendAsync(command, cancellationToken);

        if (result.IsFailure)
        {
            return LedgerHttp.Error(result.Error);
        }

        return Results.NoContent();
    }
}
