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

    public static readonly Error InexactAmount = new(
        "Transaction.InexactAmount",
        "The transaction amount must have at most 15 integer digits and four decimal places.");

    public static readonly Error NotFound = new(
        "Transaction.NotFound",
        "A transaction with the specified ID was not found.");

    public static readonly Error Forbidden = new(
        "Transaction.Forbidden",
        "You do not have permission to change this transaction.");
}
