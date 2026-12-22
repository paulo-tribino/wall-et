using Application.Abstractions.Messaging;
using Application.Dtos;
using Application.UseCases.Ledgers.Queries.GetLedger;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Ledgers.GetById;

internal sealed class GetLedger : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(LedgerHttp.LedgerRoute, HandleAsync)
            .WithTags(Tags.Ledgers)
            .WithSummary("Get an accessible ledger")
            .Produces<LedgerDto>()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .RequireAuthorization();
    }

    private static async Task<IResult> HandleAsync(
        Guid ledgerId,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var query = new GetLedgerQuery(ledgerId, context.GetRequiredUserId());

        var result = await sender.SendAsync(query, cancellationToken);

        if (result.IsFailure)
        {
            return LedgerHttp.Error(result.Error);
        }

        return Results.Ok(result.Value);
    }
}
