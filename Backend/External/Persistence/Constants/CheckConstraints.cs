namespace Persistence.Constants;

internal static class CheckConstraints
{
    internal const string TransactionAmountName = "CK_Transactions_Amount";

    internal const string TransactionAmountSql = "\"Amount\" > 0";
}
