using Application.Abstractions.Messaging;
using Application.UseCases.Users.Commands.DeleteUser;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Users.Delete;

internal sealed class DeleteUser : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(UserHttp.MeRoute, DeleteUserHandlerAsync)
            .WithTags(Tags.Users)
            .WithSummary("Delete a user")
            .WithDescription("Soft-deletes the authenticated user's own account and coordinates ledger ownership.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
    }

    private static async Task<IResult> DeleteUserHandlerAsync(
        HttpContext httpContext,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var actorId = httpContext.GetRequiredUserId();

        var command = new DeleteUserCommand(actorId, deletedBy: actorId);

        var result = await sender.SendAsync(command, cancellationToken);

        if (result.IsFailure)
        {
            return UserHttp.Error(result.Error);
        }

        return Results.NoContent();
    }
}
