namespace Application.Locks;

internal static class LedgerLock
{
    private const string LedgerPrefix = "ledger:";

    public static string GetKey(Guid ledgerId) => $"{LedgerPrefix}{ledgerId:N}";

    /// <summary>
    /// Returns the keys in the order every operation must acquire them to avoid deadlocks.
    /// </summary>
    public static string[] GetOrderedKeys(IEnumerable<Guid> ledgerIds)
    {
        return ledgerIds
            .Select(GetKey)
            .Order(StringComparer.Ordinal)
            .ToArray();
    }
}
