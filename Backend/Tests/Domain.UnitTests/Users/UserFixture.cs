using Domain.Entities.Users;

namespace Domain.UnitTests.Users;

internal static class UserFixture
{
    public static User CreateUser()
    {
        return User.Create(
            "Name",
            "username",
            "user@example.com",
            "hash",
            null);
    }
}
