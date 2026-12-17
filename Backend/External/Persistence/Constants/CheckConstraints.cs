namespace Persistence.Constants;

internal static class CheckConstraints
{
    internal const string TransactionAmountName = "CK_Transactions_Amount";

    internal const string TransactionAmountSql = "\"Amount\" > 0";

    internal const string GoalTargetAmountName = "CK_Goals_TargetAmount";

    internal const string GoalTargetAmountSql = "\"TargetAmount\" > 0";
}
