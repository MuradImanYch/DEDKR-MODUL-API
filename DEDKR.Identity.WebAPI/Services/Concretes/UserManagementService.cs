using DEDKR.Identity.WebAPI.DTOs.Keycloak;
using DEDKR.Identity.WebAPI.DTOs.User;
using DEDKR.Identity.WebAPI.Options.Keycloak;
using DEDKR.Identity.WebAPI.Services.Abstracts;
using Microsoft.Extensions.Options;

namespace DEDKR.Identity.WebAPI.Services.Concretes;

public sealed class UserManagementService(IKeycloakService kc, ICurrentUserService current, IOptions<KeycloakOptions> options, ILogger<UserManagementService> logger) : IUserManagementService
{
    public async Task<UserGetDTO[]> GetAllAsync(string? search, int first, int max, CancellationToken ct) =>
        await kc.GetAsync<UserGetDTO[]>($"users?first={first}&max={max}&search={Uri.EscapeDataString(search ?? "")}", ct);

    public Task<UserGetDTO> GetAsync(Guid uid, CancellationToken ct) => kc.GetAsync<UserGetDTO>($"users/{uid}", ct);

    public async Task StoreAsync(UserStoreDTO dto, CancellationToken ct)
    {
        if (dto.Username.StartsWith("service-account-", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Reserved username.");
        await kc.SendAdminAsync(HttpMethod.Post, "users", new
        {
            username = dto.Username.Trim(), firstName = dto.FirstName.Trim(), lastName = dto.LastName.Trim(), email = dto.Email.Trim(), enabled = dto.Enabled,
            attributes = new Dictionary<string, string[]> { ["fin"] = new[] { dto.Fin } },
            emailVerified = false, requiredActions = new[] { "UPDATE_PASSWORD" },
            credentials = new[] { new { type = "password", value = dto.TemporaryPassword, temporary = true } }
        }, ct);
        logger.LogInformation("User created by {Actor}", current.Uid);
    }

    private async Task<UserGetDTO> RequireMutableAsync(Guid uid, CancellationToken ct)
    {
        var user = await GetAsync(uid, ct);
        if (uid == current.Uid || user.ServiceAccountClientId is not null || user.Username.StartsWith("service-account-", StringComparison.OrdinalIgnoreCase))
            throw new ManagementForbiddenException();
        // Central administrators and realm administrators are managed directly in Keycloak.
        foreach (var clientId in new[] { options.Value.Audience, "realm-management" })
        {
            var client = await kc.GetClientByClientIdAsync(clientId, ct) ?? throw new InvalidOperationException("Management client missing.");
            var roles = await kc.GetAsync<KeycloakRoleDTO[]>($"users/{uid}/role-mappings/clients/{client.Id}/composite", ct);
            if (roles.Any(r => clientId == "realm-management" || r.Name is "applications.manage" or "users.manage" or "roles.manage"))
                throw new ManagementForbiddenException();
        }
        return user;
    }

    public async Task UpdateAsync(Guid uid, UserUpdateDTO dto, CancellationToken ct)
    {
        var user = await RequireMutableAsync(uid, ct);
        var raw = await kc.GetAsync<System.Text.Json.JsonElement>($"users/{uid}", ct);
        var attributes = raw.TryGetProperty("attributes", out var attrs) ? attrs : System.Text.Json.JsonSerializer.SerializeToElement(new Dictionary<string, string[]>());
        await kc.SendAdminAsync(HttpMethod.Put, $"users/{uid}", new
        {
            username = user.Username, attributes, firstName = dto.FirstName.Trim(), lastName = dto.LastName.Trim(), email = dto.Email.Trim(), enabled = dto.Enabled!.Value,
            emailVerified = user.EmailVerified && string.Equals(user.Email, dto.Email.Trim(), StringComparison.Ordinal)
        }, ct);
        if (!dto.Enabled.Value) await kc.SendAdminAsync(HttpMethod.Post, $"users/{uid}/logout", null, ct);
        logger.LogInformation("User {User} updated by {Actor}", uid, current.Uid);
    }

    public async Task ResetPasswordAsync(Guid uid, UserPasswordDTO dto, CancellationToken ct)
    {
        await RequireMutableAsync(uid, ct);
        await kc.SendAdminAsync(HttpMethod.Put, $"users/{uid}/reset-password", new { type = "password", value = dto.TemporaryPassword, temporary = true }, ct);
        await kc.SendAdminAsync(HttpMethod.Post, $"users/{uid}/logout", null, ct);
        logger.LogInformation("Password reset for {User} by {Actor}", uid, current.Uid);
    }

    public async Task LogoutAsync(Guid uid, CancellationToken ct)
    {
        await RequireMutableAsync(uid, ct);
        await kc.SendAdminAsync(HttpMethod.Post, $"users/{uid}/logout", null, ct);
        logger.LogInformation("Sessions revoked for {User} by {Actor}", uid, current.Uid);
    }

    public async Task DeleteAsync(Guid uid, CancellationToken ct)
    {
        await RequireMutableAsync(uid, ct);
        await kc.SendAdminAsync(HttpMethod.Delete, $"users/{uid}", null, ct);
        logger.LogInformation("User {User} deleted by {Actor}", uid, current.Uid);
    }
}
