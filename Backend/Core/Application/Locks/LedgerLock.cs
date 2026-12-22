namespace Application.Locks;

internal static class LedgerLock
{
    private const string LedgerPrefix = "ledger:";

    public static string GetKey(Guid ledgerId) => $"{LedgerPrefix}{ledgerId:N}";
}
