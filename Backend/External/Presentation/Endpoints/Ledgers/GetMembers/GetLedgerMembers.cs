using Application.Abstractions.Messaging;
using Application.Dtos;
using Application.Dtos.Base;
using Application.UseCases.Ledgers.Queries.GetLedgerMembers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Ledgers.GetMembers;

internal sealed class GetLedgerMembers : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(LedgerHttp.MembersRoute, HandleAsync)
            .WithTags(Tags.Ledgers)
            .WithSummary("List active ledger memberships")
            .WithDescription(
                "Returns items ordered by ID. Pass nextCursor as cursor to get the next page. " +
                "pageSize defaults to 20 and accepts 1 through 100.")
            .Produces<CursorPage<LedgerMemberDto>>()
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
        var query = new GetLedgerMembersQuery(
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
