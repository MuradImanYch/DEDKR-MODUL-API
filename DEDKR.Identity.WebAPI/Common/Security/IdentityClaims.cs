using System.Security.Claims;
using System.Text.Json;

namespace DEDKR.Identity.WebAPI.Common.Security;

public static class IdentityClaims
{
    public static string[] Read(ClaimsPrincipal? user, string type) =>
        (user?.FindAll(type).SelectMany(c => Parse(c.Value)) ?? [])
        .Where(s => !string.IsNullOrWhiteSpace(s)).Distinct(StringComparer.Ordinal).ToArray();

    private static IEnumerable<string> Parse(string value)
    {
        if (!value.StartsWith('[')) return [value];
        try { return JsonSerializer.Deserialize<string[]>(value) ?? []; }
        catch (JsonException) { return []; }
    }

    public static Dictionary<string, string[]> ClientRoles(ClaimsPrincipal? user)
    {
        var result = new Dictionary<string, string[]>(StringComparer.Ordinal);
        var raw = user?.FindFirst("resource_access")?.Value;
        if (raw is null) return result;
        try
        {
            using var doc = JsonDocument.Parse(raw);
            foreach (var client in doc.RootElement.EnumerateObject())
                if (client.Value.TryGetProperty("roles", out var roles))
                    result[client.Name] = roles.Deserialize<string[]>() ?? [];
        }
        catch (JsonException) { }
        catch (InvalidOperationException) { }
        return result;
    }
}
