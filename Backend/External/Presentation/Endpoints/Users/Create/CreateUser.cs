using Application.Abstractions.Messaging;
using Application.UseCases.Users.Commands.CreateUser;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;

namespace Presentation.Endpoints.Users.Create;

internal sealed class CreateUser : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(UserHttp.BaseRoute, CreateUserHandlerAsync)
            .WithTags(Tags.Users)
            .WithSummary("Create a new user")
            .WithDescription("Creates a new user account with the provided name, username, email and password.")
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .AllowAnonymous();
    }

    private static async Task<IResult> CreateUserHandlerAsync(
        CreateUserRequest request,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var command = new CreateUserCommand(
            request.name,
            request.username,
            request.email,
            request.password,
            createdBy: null);

        var result = await sender.SendAsync(command, cancellationToken);

        if (result.IsFailure)
        {
            return UserHttp.Error(result.Error);
        }

        return Results.Created($"{UserHttp.BaseRoute}/{result.Value}", result.Value);
    }
}
