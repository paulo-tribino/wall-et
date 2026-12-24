using Domain.Entities.Authentication;

namespace Domain.UnitTests.Authentication;

internal static class RefreshTokenFixture
{
    public static RefreshToken CreateSession(DateTime createdAt)
    {
        return RefreshToken.CreateSession(
            Guid.NewGuid(),
            "hash",
            createdAt,
            createdAt.AddDays(1));
    }
}
