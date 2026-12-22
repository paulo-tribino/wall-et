namespace Application.Locks;

internal static class UserLock
{
    private const string Prefix = "user:";

    public static string GetKey(Guid userId) => $"{Prefix}{userId:N}";
}
