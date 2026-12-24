using Domain.Entities.Ledgers;
using Domain.Enums;

namespace Domain.UnitTests.Ledgers;

internal static class LedgerFixture
{
    public static Ledger CreateLedger(
        Guid ownerId,
        string name = "Ledger",
        string? description = null)
    {
        return Ledger.Create(
            name,
            description,
            "EUR",
            ownerId).Value!;
    }

    public static Ledger CreateLedgerFor(Guid userId, LedgerRole role)
    {
        if (role == LedgerRole.Owner)
        {
            return CreateLedger(userId);
        }

        var ownerId = Guid.NewGuid();
        var ledger = CreateLedger(ownerId);

        ledger.AddMember(
            userId,
            role,
            ownerId);

        return ledger;
    }
}
