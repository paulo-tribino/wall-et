using Domain.Errors.Ledgers;
using Domain.Errors.Transactions;
using Domain.Errors.Users;
using Microsoft.AspNetCore.Http;
using SharedKernel;

namespace Presentation.Endpoints.Ledgers;

internal static class LedgerHttp
{
    private const string LedgerIdParameter = "{ledgerId:guid}";
    private const string TransactionIdParameter = "{transactionId:guid}";

    public const string BaseRoute = "/api/ledgers";
    public const string LedgerRoute = BaseRoute + "/" + LedgerIdParameter;
    public const string MembersRoute = LedgerRoute + "/members";
    public const string MemberRoute = MembersRoute + "/{memberId:guid}";
    public const string MemberRoleRoute = MemberRoute + "/role";
    public const string TransactionsRoute = LedgerRoute + "/transactions";
    public const string TransactionRoute = TransactionsRoute + "/" + TransactionIdParameter;

    public static string TransactionPath(Guid ledgerId, Guid transactionId)
    {
        return TransactionRoute
            .Replace(LedgerIdParameter, ledgerId.ToString())
            .Replace(TransactionIdParameter, transactionId.ToString());
    }

    public static IResult Error(Error error)
    {
        if (error == UserErrors.NotFound)
        {
            return Results.Unauthorized();
        }

        if (error == LedgerErrors.NotFound ||
            error == LedgerMemberErrors.NotFound ||
            error == TransactionErrors.NotFound)
        {
            return Results.NotFound(error);
        }

        if (error == LedgerErrors.Forbidden || error == TransactionErrors.Forbidden)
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
