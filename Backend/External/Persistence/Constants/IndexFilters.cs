namespace Persistence.Constants;

internal static class IndexFilters
{
    internal const string ActiveMembership = "\"DeletedAt\" IS NULL";

    internal const string ActiveUser = "\"DeletedAt\" IS NULL";
}
