using Application.Abstractions.Messaging;
using Application.UseCases.Ledgers.Commands.UpdateLedger;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Ledgers.Update;

internal sealed class UpdateLedger : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(LedgerHttp.LedgerRoute, HandleAsync)
            .WithTags(Tags.Ledgers)
            .WithSummary("Update a ledger")
            .WithDescription("Owners may change currency without converting stored amounts.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();
    }

    private static async Task<IResult> HandleAsync(
        Guid ledgerId,
        UpdateLedgerRequest request,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var command = new UpdateLedgerCommand(
            ledgerId,
            request.Name,
            request.Description,
            request.Currency,
            context.GetRequiredUserId());

        var result = await sender.SendAsync(command, cancellationToken);

        if (result.IsFailure)
        {
            return LedgerHttp.Error(result.Error);
        }

        return Results.NoContent();
    }
}
