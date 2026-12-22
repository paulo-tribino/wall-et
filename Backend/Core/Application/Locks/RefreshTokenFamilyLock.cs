namespace Application.Locks;

internal static class RefreshTokenFamilyLock
{
    private const string Prefix = "refresh-family:";

    public static string GetKey(Guid familyId) => $"{Prefix}{familyId:N}";
}
