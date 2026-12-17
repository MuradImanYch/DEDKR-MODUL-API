using System.Net;
using System.Text.Json;
using DEDKR.Identity.WebAPI.DTOs.Keycloak;
using DEDKR.Identity.WebAPI.Services.Abstracts;

namespace DEDKR.Identity.WebAPI.Services.Concretes;

internal static class KeycloakAdminExtensions
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    internal static async Task<T> GetAsync<T>(this IKeycloakService kc, string path, CancellationToken ct)
    {
        var json = await kc.SendAdminAsync(HttpMethod.Get, path, null, ct);
        if (json is null) throw new HttpRequestException("Empty Keycloak response.");
        var value = json.Value.Deserialize<T>(JsonOptions);
        if (value is null) throw new HttpRequestException("Invalid Keycloak response.");
        return value;
    }
    internal static async Task<KeycloakRoleDTO> EnsureRoleAsync(this IKeycloakService kc, Guid client, string name, string description, CancellationToken ct)
    {
        var path = $"clients/{client}/roles";
        try { return await kc.GetAsync<KeycloakRoleDTO>($"{path}/{Uri.EscapeDataString(name)}", ct); }
        catch (KeycloakAdminException e) when (e.UpstreamStatus == HttpStatusCode.NotFound)
        {
            try { await kc.SendAdminAsync(HttpMethod.Post, path, new { name, description }, ct); }
            catch (KeycloakAdminException ex) when (ex.UpstreamStatus == HttpStatusCode.Conflict) { }
            return await kc.GetAsync<KeycloakRoleDTO>($"{path}/{Uri.EscapeDataString(name)}", ct);
        }
    }
    internal static void RequireSimpleRole(KeycloakRoleDTO role, Guid client)
    {
        if (role.Composite || !role.ClientRole || !Guid.TryParse(role.ContainerId, out var container) || container != client)
            throw new ManagementForbiddenException();
    }
}
