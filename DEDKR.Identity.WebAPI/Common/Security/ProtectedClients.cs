namespace DEDKR.Identity.WebAPI.Common.Security;

public static class ProtectedClients
{
    public static bool IsProtected(string id) => id.StartsWith("dedkr-identity-", StringComparison.OrdinalIgnoreCase) ||
        new[] { "account", "account-console", "admin-cli", "broker", "realm-management", "security-admin-console", "dedkr-portal", "dedkr-apps", "dedkr-archive-parcel" }
        .Contains(id, StringComparer.OrdinalIgnoreCase);
}
