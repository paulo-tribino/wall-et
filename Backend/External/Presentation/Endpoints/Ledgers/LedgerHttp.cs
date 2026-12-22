using Domain.Errors.Ledgers;
using Domain.Errors.Users;
using Microsoft.AspNetCore.Http;
using SharedKernel;

namespace Presentation.Endpoints.Ledgers;

internal static class LedgerHttp
{
    public const string BaseRoute = "/api/ledgers";
    public const string LedgerRoute = BaseRoute + "/{ledgerId:guid}";
    public const string MembersRoute = LedgerRoute + "/members";
    public const string MemberRoute = MembersRoute + "/{memberId:guid}";
    public const string MemberRoleRoute = MemberRoute + "/role";

    public static IResult Error(Error error)
    {
        if (error == UserErrors.NotFound)
        {
            return Results.Unauthorized();
        }

        if (error == LedgerErrors.NotFound || error == LedgerMemberErrors.NotFound)
        {
            return Results.NotFound(error);
        }

        if (error == LedgerErrors.Forbidden)
        {
            return Results.Forbid();
        }

        if (error == LedgerMemberErrors.LastOwner)
        {
            return Results.Conflict(error);
        }

        return Results.BadRequest(error);
    }
}
