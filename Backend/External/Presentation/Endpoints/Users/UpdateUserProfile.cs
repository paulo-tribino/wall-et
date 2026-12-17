using Application.Abstractions.Messaging;
using Application.UseCases.Users.Commands.UpdateUserProfile;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;

namespace Presentation.Endpoints.Users;

internal sealed class UpdateUserProfile : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut("/api/users/{id:guid}/profile", UpdateUserProfileHandlerAsync)
            .WithTags(Tags.Users)
            .WithSummary("Update user profile")
            .WithDescription("Updates the name, username and email of the specified user.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound)
            .AllowAnonymous();
    }

    private static async Task<IResult> UpdateUserProfileHandlerAsync(
        Guid id,
        UpdateUserProfileRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var command = new UpdateUserProfileCommand(
            id,
            request.name,
            request.username,
            request.email,
            updatedBy: null);

        var result = await sender.SendAsync(command, cancellationToken);

        if (result.IsFailure)
        {
            return Results.BadRequest(result.Error);
        }

        return Results.NoContent();
    }
}
