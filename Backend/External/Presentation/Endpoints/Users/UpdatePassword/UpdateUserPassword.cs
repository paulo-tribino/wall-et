using Application.Abstractions.Messaging;
using Application.UseCases.Users.Commands.UpdateUserPassword;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Users.UpdatePassword;

internal sealed class UpdateUserPassword : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(UserHttp.MePasswordRoute, UpdateUserPasswordHandlerAsync)
            .WithTags(Tags.Users)
            .WithSummary("Update user password")
            .WithDescription(
                "Updates the password of the authenticated user. The current password must be provided for verification.")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
    }

    private static async Task<IResult> UpdateUserPasswordHandlerAsync(
        UpdateUserPasswordRequest request,
        HttpContext httpContext,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var command = new UpdateUserPasswordCommand(
            httpContext.GetRequiredUserId(),
            request.currentPassword,
            request.newPassword);

        var result = await sender.SendAsync(command, cancellationToken);

        if (!result.IsSuccess)
        {
            return UserHttp.Error(result.Error);
        }

        return Results.NoContent();
    }
}
