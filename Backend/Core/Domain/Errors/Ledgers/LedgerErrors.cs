using SharedKernel;

namespace Domain.Errors.Ledgers;

public static class LedgerErrors
{
    public static readonly Error NotFound = new(
        "Ledger.NotFound",
        "A ledger with the specified ID was not found.");

    public static readonly Error Forbidden = new(
        "Ledger.Forbidden",
        "Only a ledger Owner can perform this operation.");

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
