using Domain.Entities.Ledgers;
using Domain.Enums;

namespace Domain.UnitTests.Ledgers;

internal static class LedgerMemberFixture
{
    public static LedgerMember CreateMember(LedgerRole role, Guid? creatorId = null)
    {
        return LedgerMember.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            role,
            creatorId ?? Guid.NewGuid()).Value!;
    }
}
