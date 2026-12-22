using Application.Abstractions.Messaging;
using Application.Dtos;
using Application.UseCases.Users.Queries.GetUserById;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Users.GetById;

internal sealed class GetUserById : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapGet(UserHttp.ByIdRoute, GetUserByIdHandlerAsync)
            .WithTags(Tags.Users)
            .WithSummary("Get a user by ID")
            .WithDescription("Returns the user with the specified ID.")
            .Produces<UserDto>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
    }

    private static async Task<IResult> GetUserByIdHandlerAsync(
        Guid id,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var query = new GetUserByIdQuery(id, context.GetRequiredUserId());

        var result = await sender.SendAsync(query, cancellationToken);

        if (result.IsFailure)
        {
            return UserHttp.Error(result.Error);
        }

        return Results.Ok(result.Value);
    }
}
