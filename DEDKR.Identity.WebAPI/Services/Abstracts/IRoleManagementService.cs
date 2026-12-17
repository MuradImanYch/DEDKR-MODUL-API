using DEDKR.Identity.WebAPI.DTOs.Keycloak;
using DEDKR.Identity.WebAPI.DTOs.Role;
namespace DEDKR.Identity.WebAPI.Services.Abstracts;
public interface IRoleManagementService
{
    Task<KeycloakRoleDTO[]> ListAsync(Guid app, CancellationToken ct);
    Task StoreAsync(Guid app, RoleStoreDTO dto, CancellationToken ct);
    Task UpdateAsync(Guid app, string role, RoleUpdateDTO dto, CancellationToken ct);
    Task DeleteAsync(Guid app, string role, CancellationToken ct);
    Task<object> GetUserAccessAsync(Guid app, Guid user, CancellationToken ct);
    Task SetUserRoleAsync(Guid app, Guid user, string role, bool grant, CancellationToken ct);
    Task SetAccessAsync(Guid app, Guid user, bool grant, CancellationToken ct);
}
