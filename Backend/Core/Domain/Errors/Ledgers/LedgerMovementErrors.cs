using SharedKernel;

namespace Domain.Errors.Ledgers;

public static class LedgerMovementErrors
{
    public static readonly Error InvalidType = new(
        "LedgerMovement.InvalidType",
        "The ledger movement type is not supported.");

    public static readonly Error AlreadyExists = new(
        "LedgerMovement.AlreadyExists",
        "The transaction already has an active movement in this ledger.");
}
