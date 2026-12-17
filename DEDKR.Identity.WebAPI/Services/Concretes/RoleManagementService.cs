using DEDKR.Identity.WebAPI.Common.Security;
using DEDKR.Identity.WebAPI.DTOs.Keycloak;
using DEDKR.Identity.WebAPI.DTOs.Role;
using DEDKR.Identity.WebAPI.DTOs.User;
using DEDKR.Identity.WebAPI.Entities;
using DEDKR.Identity.WebAPI.Enums;
using DEDKR.Identity.WebAPI.Options.Keycloak;
using DEDKR.Identity.WebAPI.Repositories.Abstracts;
using DEDKR.Identity.WebAPI.Services.Abstracts;
using Microsoft.Extensions.Options;

namespace DEDKR.Identity.WebAPI.Services.Concretes;

public sealed class RoleManagementService(IKeycloakService kc, IApplicationReadRepository apps, IOptions<KeycloakOptions> options, ICurrentUserService current, ILogger<RoleManagementService> logger) : IRoleManagementService
{
    private async Task<Application> RequireAppAsync(Guid uid, CancellationToken ct)
    {
        var app = await apps.GetByConditionAsync(a => a.Uid == uid && !a.IsDeleted, false, ct) ?? throw new KeyNotFoundException("Application tapılmadı.");
        if (ProtectedClients.IsProtected(app.ClientId) || ProtectedClients.IsProtected(app.Code) || app.SynchronizationStatus != SynchronizationStatus.Synchronized || app.Version != app.SynchronizedVersion || app.KeycloakClientId is null)
            throw new InvalidOperationException("Application is not synchronized or is protected.");
        var client = await kc.GetClientByIdAsync(app.KeycloakClientId.Value, ct);
        if (client is null || client.ClientId != app.ClientId || client.Attributes is null || !client.Attributes.TryGetValue("dedkr.application.id", out var owner) || !Guid.TryParse(owner, out var id) || id != uid)
            throw new ManagementForbiddenException();
        return app;
    }
    private async Task<Guid> PermissionClientAsync(CancellationToken ct) => (await kc.GetClientByClientIdAsync(options.Value.Audience, ct) ?? throw new InvalidOperationException("Permission client missing.")).Id;
    private async Task RequireUserAsync(Guid uid, CancellationToken ct)
    {
        var user = await kc.GetAsync<UserGetDTO>($"users/{uid}", ct);
        if (user.ServiceAccountClientId is not null || user.Username.StartsWith("service-account-", StringComparison.OrdinalIgnoreCase)) throw new ManagementForbiddenException();
    }
    private async Task<KeycloakRoleDTO> RoleAsync(Guid client, string role, CancellationToken ct)
    {
        var result = await kc.GetAsync<KeycloakRoleDTO>($"clients/{client}/roles/{Uri.EscapeDataString(role)}", ct);
        KeycloakAdminExtensions.RequireSimpleRole(result, client);
        return result;
    }
    public async Task<KeycloakRoleDTO[]> ListAsync(Guid app, CancellationToken ct)
    {
        var a = await RequireAppAsync(app, ct);
        return await kc.GetAsync<KeycloakRoleDTO[]>($"clients/{a.KeycloakClientId}/roles", ct);
    }
    public async Task StoreAsync(Guid app, RoleStoreDTO dto, CancellationToken ct)
    {
        var a = await RequireAppAsync(app, ct);
        var client = a.KeycloakClientId!.Value;
        var role = await kc.EnsureRoleAsync(client, dto.Name, dto.Description ?? "", ct);
        KeycloakAdminExtensions.RequireSimpleRole(role, client);
        // Scope custom role to its own application only, including retries.
        var path = $"clients/{client}/scope-mappings/clients/{client}";
        var existing = await kc.GetAsync<KeycloakRoleDTO[]>(path, ct);
        if (existing.All(r => r.Id != role.Id)) await kc.SendAdminAsync(HttpMethod.Post, path, new[] { role }, ct);
        logger.LogInformation("Role {Role} created for {App} by {Actor}", dto.Name, app, current.Uid);
    }
    public async Task UpdateAsync(Guid app, string role, RoleUpdateDTO dto, CancellationToken ct)
    {
        var a = await RequireAppAsync(app, ct);
        var item = await RoleAsync(a.KeycloakClientId!.Value, role, ct);
        await kc.SendAdminAsync(HttpMethod.Put, $"clients/{a.KeycloakClientId}/roles/{Uri.EscapeDataString(role)}", new { id = item.Id, name = item.Name, description = dto.Description, composite = false, clientRole = true, containerId = item.ContainerId }, ct);
        logger.LogInformation("Role {Role} updated for {App} by {Actor}", role, app, current.Uid);
    }
    public async Task DeleteAsync(Guid app, string role, CancellationToken ct)
    {
        var a = await RequireAppAsync(app, ct);
        if (role is "admin" or "user") throw new ManagementForbiddenException();
        await RoleAsync(a.KeycloakClientId!.Value, role, ct);
        await kc.SendAdminAsync(HttpMethod.Delete, $"clients/{a.KeycloakClientId}/roles/{Uri.EscapeDataString(role)}", null, ct);
        logger.LogInformation("Role {Role} deleted for {App} by {Actor}", role, app, current.Uid);
    }
    public async Task<object> GetUserAccessAsync(Guid app, Guid user, CancellationToken ct)
    {
        var a = await RequireAppAsync(app, ct);
        await RequireUserAsync(user, ct);
        var permissionClient = await PermissionClientAsync(ct);
        var direct = await kc.GetAsync<KeycloakRoleDTO[]>($"users/{user}/role-mappings/clients/{a.KeycloakClientId}", ct);
        var effective = await kc.GetAsync<KeycloakRoleDTO[]>($"users/{user}/role-mappings/clients/{a.KeycloakClientId}/composite", ct);
        var directPermissions = await kc.GetAsync<KeycloakRoleDTO[]>($"users/{user}/role-mappings/clients/{permissionClient}", ct);
        var effectivePermissions = await kc.GetAsync<KeycloakRoleDTO[]>($"users/{user}/role-mappings/clients/{permissionClient}/composite", ct);
        var permission = $"{a.Code}.access";
        return new { permission, hasDirectAccess = directPermissions.Any(r => r.Name == permission), hasAccess = effectivePermissions.Any(r => r.Name == permission), directRoles = direct.Select(r => r.Name), effectiveRoles = effective.Select(r => r.Name) };
    }
    private async Task SetRoleAsync(Guid client, Guid user, string role, bool grant, CancellationToken ct)
    {
        await RequireUserAsync(user, ct);
        var item = await RoleAsync(client, role, ct);
        await kc.SendAdminAsync(grant ? HttpMethod.Post : HttpMethod.Delete, $"users/{user}/role-mappings/clients/{client}", new[] { item }, ct);
    }
    public async Task SetUserRoleAsync(Guid app, Guid user, string role, bool grant, CancellationToken ct)
    {
        var a = await RequireAppAsync(app, ct);
        await SetRoleAsync(a.KeycloakClientId!.Value, user, role, grant, ct);
        logger.LogInformation("Role {Role} grant={Grant} for user {User}, app {App} by {Actor}", role, grant, user, app, current.Uid);
    }
    public async Task SetAccessAsync(Guid app, Guid user, bool grant, CancellationToken ct)
    {
        var a = await RequireAppAsync(app, ct);
        await SetRoleAsync(await PermissionClientAsync(ct), user, $"{a.Code}.access", grant, ct);
        logger.LogInformation("Access grant={Grant} for user {User}, app {App} by {Actor}", grant, user, app, current.Uid);
    }
}
