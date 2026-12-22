using SharedKernel;

namespace Domain.Errors.Ledgers;

public static class LedgerMemberErrors
{
    public static readonly Error NotFound = new(
        "LedgerMember.NotFound",
        "A membership with the specified ID was not found.");

    public static readonly Error LastOwner = new(
        "LedgerMember.LastOwner",
        "The last active Owner cannot be removed or demoted.");

    public static readonly Error AlreadyMember = new(
        "LedgerMember.AlreadyMember",
        "The user is already an active member of this ledger.");

    public static readonly Error InvalidRole = new(
        "LedgerMember.InvalidRole",
        "The ledger member role is not supported.");
}
