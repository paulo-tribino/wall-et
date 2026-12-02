namespace Application.UseCases.Authentication;

internal static class RefreshTokenFamilyLock
{
    private const string Prefix = "refresh-family:";

    public static string GetKey(Guid familyId)
    {
        return $"{Prefix}{familyId:N}";
    }
}
