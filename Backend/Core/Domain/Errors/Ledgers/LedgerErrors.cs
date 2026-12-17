using SharedKernel;

namespace Domain.Errors.Ledgers;

public static class LedgerErrors
{
    public static readonly Error InvalidName = new(
        "Ledger.InvalidName",
        "The ledger name exceeds the maximum length or is missing.");

    public static readonly Error InvalidDescription = new(
        "Ledger.InvalidDescription",
        "The ledger description exceeds the maximum length.");

    public static readonly Error InvalidCurrency = new(
        "Ledger.InvalidCurrency",
        "The currency must contain three uppercase letters.");
}
