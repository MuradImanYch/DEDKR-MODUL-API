using DEDKR.Identity.WebAPI.Common.Security;
using DEDKR.Identity.WebAPI.Services.Abstracts;

namespace DEDKR.Identity.WebAPI.Services.Concretes;

/// <summary>Read-only portal catalog. No Identity DB or module DB dependency.</summary>
public sealed class KeycloakPortalCatalog(
    IKeycloakService keycloak,
    ICurrentUserService currentUserService,
    IWebHostEnvironment environment,
    ILogger<KeycloakPortalCatalog> logger)
{
    public async Task<IReadOnlyList<PortalApplication>> GetMyApplicationsAsync(CancellationToken ct)
    {
        var current = currentUserService.GetCurrentUser();
        // The same explicit <clientId>.access convention used by module authorization.
        // Do not treat a generic admin role, an audience, or an arbitrary client as access.
        var ids = current.Permissions
            .Where(p => p.EndsWith(".access", StringComparison.Ordinal) && p.Length > 7)
            .Select(p => p[..^7])
            .Where(id => !ProtectedClients.IsProtected(id) &&
                         !string.Equals(id, "dedkr-archive-parcel", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToArray();

        var result = new List<PortalApplication>();
        foreach (var id in ids)
        {
            ct.ThrowIfCancellationRequested();
            // Existing implementation issues GET /admin/realms/{realm}/clients?clientId=...
            // No POST/PUT/DELETE on any client; no import, adopt or outbox operation.
            var client = await keycloak.GetClientByClientIdAsync(id, ct);
            if (client is null || !client.Enabled || client.Id == Guid.Empty ||
                !string.Equals(client.ClientId, id, StringComparison.Ordinal) ||
                !string.Equals(client.Protocol, "openid-connect", StringComparison.Ordinal))
                continue;

            // Home URL (baseUrl) is the explicit launch destination, not a redirect URI.
            var url = ResolveLaunchUrl(client.BaseUrl, client.RootUrl, environment.IsDevelopment());
            if (url is null)
            {
                logger.LogWarning("Portal client {ClientId} has no valid Home URL; not displayed.", id);
                continue;
            }

            result.Add(new PortalApplication(
                client.Id, id, id,
                string.IsNullOrWhiteSpace(client.Name) ? id : client.Name.Trim(),
                client.Description, url, 0, true, true, false));
        }
        return result.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
                     .ThenBy(x => x.ClientId, StringComparer.Ordinal).ToArray();
    }

    internal static string? ResolveLaunchUrl(string? home, string? root, bool development)
    {
        if (string.IsNullOrWhiteSpace(home)) return null;
        home = home.Trim();
        if (UnsafeText(home)) return null;
        // Accept explicit absolute Home URLs; otherwise only resolve against a valid Root URL.
        if (Uri.TryCreate(home, UriKind.Absolute, out var absolute) &&
            (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
            return Allowed(absolute, development) ? absolute.AbsoluteUri : null;
        if (home.StartsWith("//", StringComparison.Ordinal) || home.Contains(':') ||
            string.IsNullOrWhiteSpace(root) || UnsafeText(root) ||
            !Uri.TryCreate(root, UriKind.Absolute, out var baseUri) || !Allowed(baseUri, development) ||
            !Uri.TryCreate(baseUri, home, out var resolved) || !Allowed(resolved, development) ||
            !string.Equals(baseUri.Authority, resolved.Authority, StringComparison.OrdinalIgnoreCase) ||
            !string.Equals(baseUri.Scheme, resolved.Scheme, StringComparison.Ordinal))
            return null;
        return resolved.AbsoluteUri;
    }

    private static bool UnsafeText(string text) =>
        text.Contains('\\') || text.Contains('*') || text.Any(char.IsControl);

    private static bool Allowed(Uri uri, bool development) =>
        uri.IsAbsoluteUri && !string.IsNullOrWhiteSpace(uri.Host) &&
        string.IsNullOrEmpty(uri.UserInfo) &&
        (uri.Scheme == Uri.UriSchemeHttps ||
         (development && uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback));
}

// Portal-specific DTO: no fake DB synchronization status or local DB ID.
public sealed record PortalApplication(Guid Uid, string Code, string ClientId, string Name,
    string? Description, string BaseUrl, int DisplayOrder, bool IsEnabled, bool IsVisible,
    bool IsUnderMaintenance);
