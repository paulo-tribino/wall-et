using SharedKernel;

namespace Domain.Errors;

public static class LedgerMovementErrors
{
    public static readonly Error InvalidType = new(
        "LedgerMovement.InvalidType",
        "The ledger movement type is not supported.");
}
