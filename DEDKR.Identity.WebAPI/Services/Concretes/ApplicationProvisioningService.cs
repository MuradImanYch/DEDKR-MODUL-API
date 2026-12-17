using System.Text.Json;
using System.Text.Json.Nodes;
using DEDKR.Identity.WebAPI.Entities;
using DEDKR.Identity.WebAPI.DTOs.Keycloak;
using DEDKR.Identity.WebAPI.Options.Keycloak;
using DEDKR.Identity.WebAPI.Services.Abstracts;
using Microsoft.Extensions.Options;

namespace DEDKR.Identity.WebAPI.Services.Concretes;

public sealed class ApplicationProvisioningService(IKeycloakService kc, IOptions<KeycloakOptions> options)
{
    public async Task EnsureAsync(Application app, CancellationToken ct)
    {
        var client = app.KeycloakClientId ?? throw new InvalidOperationException("Client UUID missing.");
        var permissionClient = await kc.GetClientByClientIdAsync(options.Value.Audience, ct)
            ?? throw new InvalidOperationException("Permission client missing.");
        var permission = await kc.EnsureRoleAsync(permissionClient.Id, $"{app.Code}.access", $"Access to {app.Name}", ct);
        KeycloakAdminExtensions.RequireSimpleRole(permission, permissionClient.Id);
        var admin = await kc.EnsureRoleAsync(client, "admin", "Application administrator", ct);
        var user = await kc.EnsureRoleAsync(client, "user", "Application user", ct);
        KeycloakAdminExtensions.RequireSimpleRole(admin, client);
        KeycloakAdminExtensions.RequireSimpleRole(user, client);

        // Limit app token scopes: never grant central management roles to an application.
        var raw = await kc.GetAsync<JsonElement>($"clients/{client}", ct);
        if (!raw.TryGetProperty("fullScopeAllowed", out var full) || full.ValueKind != JsonValueKind.False)
            {
            var representation = JsonNode.Parse(raw.GetRawText())!.AsObject();
            representation["fullScopeAllowed"] = false;
            foreach (var key in new[] { "secret", "registrationAccessToken", "access", "protocolMappers", "defaultClientScopes", "optionalClientScopes" }) representation.Remove(key);
            await kc.SendAdminAsync(HttpMethod.Put, $"clients/{client}", representation, ct);
        }
        await EnsureScopeAsync(client, client, [admin, user], ct);
        await EnsureScopeAsync(client, permissionClient.Id, [permission], ct);
        await EnsureMapperAsync(client, "dedkr-module-audience", "oidc-audience-mapper", new()
        {
            ["included.client.audience"] = app.ClientId,
            ["access.token.claim"] = "true", ["id.token.claim"] = "false"
        }, ct);
        await EnsureMapperAsync(client, "dedkr-module-permissions", "oidc-usermodel-client-role-mapper", new()
        {
            ["usermodel.clientRoleMapping.clientId"] = options.Value.Audience,
            ["claim.name"] = "permissions", ["jsonType.label"] = "String", ["multivalued"] = "true",
            ["access.token.claim"] = "true", ["id.token.claim"] = "false", ["userinfo.token.claim"] = "false"
        }, ct);
    }

    private async Task EnsureScopeAsync(Guid client, Guid target, KeycloakRoleDTO[] roles, CancellationToken ct)
    {
        var path = $"clients/{client}/scope-mappings/clients/{target}";
        var existing = await kc.GetAsync<KeycloakRoleDTO[]>(path, ct);
        var missing = roles.Where(r => existing.All(x => x.Id != r.Id)).ToArray();
        if (missing.Length > 0) await kc.SendAdminAsync(HttpMethod.Post, path, missing, ct);
    }

    private async Task EnsureMapperAsync(Guid client, string name, string mapper, Dictionary<string,string> config, CancellationToken ct)
    {
        var path = $"clients/{client}/protocol-mappers/models";
        var existing = (await kc.GetAsync<JsonElement[]>(path, ct)).SingleOrDefault(m => m.GetProperty("name").GetString() == name);
        var model = new { name, protocol = "openid-connect", protocolMapper = mapper, config };
        if (existing.ValueKind == JsonValueKind.Undefined)
            await kc.SendAdminAsync(HttpMethod.Post, path, model, ct);
        else
        {
            var id = existing.GetProperty("id").GetString();
            var currentConfig = existing.GetProperty("config");
            if (existing.GetProperty("protocolMapper").GetString() != mapper || config.Any(kv => !currentConfig.TryGetProperty(kv.Key, out var v) || v.GetString() != kv.Value))
                await kc.SendAdminAsync(HttpMethod.Put, $"{path}/{Uri.EscapeDataString(id!)}", new { id, name, protocol = "openid-connect", protocolMapper = mapper, config }, ct);
        }
    }
}
