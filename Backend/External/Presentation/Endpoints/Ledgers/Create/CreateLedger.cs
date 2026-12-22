using Application.Abstractions.Messaging;
using Application.UseCases.Ledgers.Commands.CreateLedger;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Ledgers.Create;

internal sealed class CreateLedger : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost(LedgerHttp.BaseRoute, HandleAsync)
            .WithTags(Tags.Ledgers)
            .WithSummary("Create a ledger")
            .WithDescription("Creates a ledger and its creator's Owner membership atomically.")
            .Produces<Guid>(StatusCodes.Status201Created)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .RequireAuthorization();
    }

    private static async Task<IResult> HandleAsync(
        CreateLedgerRequest request,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var command = new CreateLedgerCommand(
            request.Name,
            request.Description,
            request.Currency,
            context.GetRequiredUserId());

        var result = await sender.SendAsync(command, cancellationToken);

        if (result.IsFailure)
        {
            return LedgerHttp.Error(result.Error);
        }

        return Results.Created($"{LedgerHttp.BaseRoute}/{result.Value}", result.Value);
    }
}
