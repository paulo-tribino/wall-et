using Application.Abstractions.Messaging;
using Application.UseCases.Users.Commands.UpdateUserProfile;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Users.UpdateProfile;

internal sealed class UpdateUserProfile : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(UserHttp.MeProfileRoute, UpdateUserProfileHandlerAsync)
            .WithTags(Tags.Users)
            .WithSummary("Update user profile")
            .WithDescription("Updates the name, username and email of the authenticated user.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
    }

    private static async Task<IResult> UpdateUserProfileHandlerAsync(
        UpdateUserProfileRequest request,
        HttpContext httpContext,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var actorId = httpContext.GetRequiredUserId();

        var command = new UpdateUserProfileCommand(
            actorId,
            request.name,
            request.username,
            request.email,
            updatedBy: actorId);

        var result = await sender.SendAsync(command, cancellationToken);

        if (result.IsFailure)
        {
            return UserHttp.Error(result.Error);
        }

        return Results.NoContent();
    }
}
