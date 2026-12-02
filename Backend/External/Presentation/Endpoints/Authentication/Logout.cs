using Application.Abstractions.Messaging;
using Application.UseCases.Authentication.Commands.Logout;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;

namespace Presentation.Endpoints.Authentication;

internal sealed class Logout : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/auth/logout", LogoutHandlerAsync)
            .WithTags(Tags.Authentication)
            .WithSummary("Log out a refresh-token session")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .AllowAnonymous();
    }

    private static async Task<IResult> LogoutHandlerAsync(
        LogoutRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var command = new LogoutCommand(request.refreshToken);

        var result = await sender.SendAsync(
            command,
            cancellationToken);

        return result.IsFailure
            ? Results.BadRequest(result.Error)
            : Results.NoContent();
    }
}
