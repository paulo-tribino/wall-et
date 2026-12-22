using Application.Abstractions.Messaging;
using Application.Dtos;
using Application.Dtos.Base;
using Application.UseCases.Users.Queries.GetUsers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Users.GetAll;

internal sealed class GetUsers : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(UserHttp.BaseRoute, GetUsersHandlerAsync)
            .WithTags(Tags.Users)
            .WithSummary("Get a cursor page of users")
            .WithDescription(
                "Returns users ordered by ID. Pass nextCursor as cursor to get the next page. " +
                "pageSize defaults to 20 and accepts 1 through 100.")
            .Produces<CursorPage<UserDto>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
    }

    private static async Task<IResult> GetUsersHandlerAsync(
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken,
        [FromQuery] int? pageSize,
        [FromQuery] Guid? cursor)
    {
        var query = new GetUsersQuery(
            context.GetRequiredUserId(),
            pageSize ?? CursorPaging.DefaultPageSize,
            cursor);

        var result = await sender.SendAsync(query, cancellationToken);

        if (result.IsFailure)
        {
            return UserHttp.Error(result.Error);
        }

        return Results.Ok(result.Value);
    }
}
