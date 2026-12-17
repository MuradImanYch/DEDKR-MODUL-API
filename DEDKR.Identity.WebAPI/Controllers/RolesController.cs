using DEDKR.Identity.WebAPI.DTOs.Role;
using DEDKR.Identity.WebAPI.Services.Abstracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DEDKR.Identity.WebAPI.Controllers;

[ApiController, Authorize(Policy = "ManageRoles"), Route("api/v1/applications/{app:guid}")]
public sealed class RolesController(IRoleManagementService service) : ControllerBase
{
    [HttpGet("roles")]
    public async Task<IActionResult> List(Guid app, CancellationToken ct) => Ok(await service.ListAsync(app, ct));
    [HttpPost("roles")]
    public async Task<IActionResult> Store(Guid app, RoleStoreDTO dto, CancellationToken ct) { await service.StoreAsync(app, dto, ct); return StatusCode(201); }
    [HttpPut("roles/{role}")]
    public async Task<IActionResult> Update(Guid app, string role, RoleUpdateDTO dto, CancellationToken ct) { await service.UpdateAsync(app, role, dto, ct); return NoContent(); }
    [HttpDelete("roles/{role}")]
    public async Task<IActionResult> Delete(Guid app, string role, CancellationToken ct) { await service.DeleteAsync(app, role, ct); return NoContent(); }
    [HttpGet("users/{user:guid}/access")]
    public async Task<IActionResult> GetAccess(Guid app, Guid user, CancellationToken ct) => Ok(await service.GetUserAccessAsync(app, user, ct));
    [HttpPut("users/{user:guid}/access")]
    public async Task<IActionResult> GrantAccess(Guid app, Guid user, CancellationToken ct) { await service.SetAccessAsync(app, user, true, ct); return NoContent(); }
    [HttpDelete("users/{user:guid}/access")]
    public async Task<IActionResult> RevokeAccess(Guid app, Guid user, CancellationToken ct) { await service.SetAccessAsync(app, user, false, ct); return NoContent(); }
    [HttpPut("users/{user:guid}/roles/{role}")]
    public async Task<IActionResult> GrantRole(Guid app, Guid user, string role, CancellationToken ct) { await service.SetUserRoleAsync(app, user, role, true, ct); return NoContent(); }
    [HttpDelete("users/{user:guid}/roles/{role}")]
    public async Task<IActionResult> RevokeRole(Guid app, Guid user, string role, CancellationToken ct) { await service.SetUserRoleAsync(app, user, role, false, ct); return NoContent(); }
}
