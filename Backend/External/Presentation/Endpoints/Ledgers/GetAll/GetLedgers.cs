using Application.Abstractions.Messaging;
using Application.Dtos;
using Application.Dtos.Base;
using Application.UseCases.Ledgers.Queries.GetLedgers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Ledgers.GetAll;

internal sealed class GetLedgers : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(LedgerHttp.BaseRoute, HandleAsync)
            .WithTags(Tags.Ledgers)
            .WithSummary("List accessible ledgers")
            .WithDescription(
                "Returns items ordered by ID. Pass nextCursor as cursor to get the next page. " +
                "pageSize defaults to 20 and accepts 1 through 100.")
            .Produces<CursorPage<LedgerDto>>()
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
    }

    private static async Task<IResult> HandleAsync(
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken,
        [FromQuery] int? pageSize,
        [FromQuery] Guid? cursor)
    {
        var query = new GetLedgersQuery(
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
