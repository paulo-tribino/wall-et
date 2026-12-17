using SharedKernel;

namespace Domain.Errors;

public static class LedgerMemberErrors
{
    public static readonly Error InvalidRole = new(
        "LedgerMember.InvalidRole",
        "The ledger member role is not supported.");
}
