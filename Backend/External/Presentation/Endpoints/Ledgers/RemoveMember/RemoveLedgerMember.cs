using Application.Abstractions.Messaging;
using Application.UseCases.Ledgers.Commands.RemoveLedgerMember;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Presentation.Constants;
using Presentation.Extensions;

namespace Presentation.Endpoints.Ledgers.RemoveMember;

internal sealed class RemoveLedgerMember : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapDelete(LedgerHttp.MemberRoute, HandleAsync)
            .WithTags(Tags.Ledgers)
            .WithSummary("Remove an existing membership")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict)
            .RequireAuthorization();
    }

    private static async Task<IResult> HandleAsync(
        Guid ledgerId,
        Guid memberId,
        HttpContext context,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var command = new RemoveLedgerMemberCommand(
            ledgerId,
            memberId,
            context.GetRequiredUserId());

        var result = await sender.SendAsync(command, cancellationToken);

        if (result.IsFailure)
        {
            return LedgerHttp.Error(result.Error);
        }

        return Results.NoContent();
    }
}
