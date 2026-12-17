using SharedKernel;

namespace Domain.Errors.Transactions;

public static class TransactionErrors
{
    public static readonly Error InvalidDescription = new(
        "Transaction.InvalidDescription",
        "The transaction description exceeds the maximum length or is missing.");

    public static readonly Error InvalidAmount = new(
        "Transaction.InvalidAmount",
        "The transaction amount must be positive.");

    public static readonly Error InvalidTimestamp =
        new("Transaction.InvalidTimestamp",
            "The transaction timestamp must be UTC.");
}
