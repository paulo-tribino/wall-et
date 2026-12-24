using Domain.Entities.Ledgers;
using Domain.Enums;

namespace Application.UnitTests.Ledgers;

internal static class LedgerFixture
{
    public static Ledger CreateLedger(
        Guid ownerId,
        string name = "Ledger")
    {
        return Ledger.Create(
            name,
            null,
            "EUR",
            ownerId).Value!;
    }

    public static Ledger CreateLedgerFor(Guid userId, LedgerRole? role)
    {
        if (role == LedgerRole.Owner)
        {
            return CreateLedger(userId);
        }

        var ownerId = Guid.NewGuid();
        var ledger = CreateLedger(ownerId);

        if (role == LedgerRole.Member)
        {
            ledger.AddMember(
                userId,
                LedgerRole.Member,
                ownerId);
        }

        return ledger;
    }
}
