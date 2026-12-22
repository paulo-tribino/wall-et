using Application.Abstractions.Messaging;
using Application.UseCases.Ledgers.Commands.ChangeLedgerMemberRole;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Ledgers.ChangeMemberRole;

internal sealed class ChangeLedgerMemberRole : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPut(LedgerHttp.MemberRoleRoute, HandleAsync)
            .WithTags(Tags.Ledgers)
            .WithSummary("Change an existing membership role")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict)
            .RequireAuthorization();
    }

    private static async Task<IResult> HandleAsync(
        Guid ledgerId,
        Guid memberId,
        ChangeLedgerMemberRoleRequest request,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var command = new ChangeLedgerMemberRoleCommand(
            ledgerId,
            memberId,
            request.Role,
            context.GetRequiredUserId());

        var result = await sender.SendAsync(command, cancellationToken);

        if (result.IsFailure)
        {
            return LedgerHttp.Error(result.Error);
        }

        return Results.NoContent();
    }
}
