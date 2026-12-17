using DEDKR.Identity.WebAPI.DTOs.User;
using DEDKR.Identity.WebAPI.Services.Abstracts;
using DEDKR.Identity.WebAPI.Services.Concretes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace DEDKR.Identity.WebAPI.Controllers;

[ApiController, Route("api/v1/business-users"), Authorize(Policy="ManageUsers"), Authorize(Policy="ManageRoles")]
public sealed class BusinessUsersController(IConfiguration config, IKeycloakService kc, IUserManagementService users, ICurrentUserService current, ILogger<BusinessProvisioningService> logger) : ControllerBase
{
    private BusinessProvisioningService Service => new(config, kc, current, logger);
    [HttpGet("dictionaries")]
    public async Task<IActionResult> Dictionaries(CancellationToken ct) => Ok(await Service.DictionariesAsync(ct));
    [HttpGet("profiles")]
    public async Task<IActionResult> Profiles([FromQuery] string? username, CancellationToken ct) => Ok(await Service.ProfilesAsync(username, ct));
    [HttpPut("{uid:guid}")]
    public async Task<IActionResult> Provision(Guid uid, BusinessProfileDTO dto, CancellationToken ct) => Ok(await Service.ProvisionAsync(uid, dto, ct));
    [HttpPost("store")]
    public async Task<IActionResult> Store(BusinessUserCreateDTO dto, CancellationToken ct)
    {
        if (dto.Account.Fin != dto.Profile.Fin) return BadRequest("FİN values must match.");
        // Do not leave a newly created Keycloak account enabled before its DB profile is ready.
        dto.Account.Enabled = false;
        dto.Account.Username = dto.Account.Username.Trim().ToLowerInvariant();
        await users.StoreAsync(dto.Account, ct);
        var list = await kc.GetAsync<UserGetDTO[]>($"users?username={Uri.EscapeDataString(dto.Account.Username.Trim())}&exact=true", ct);
        var user = list.SingleOrDefault(x => x.Username == dto.Account.Username.Trim()) ?? throw new InvalidOperationException("Created disabled account not found. Retry provisioning by UUID.");
        return StatusCode(201, await Service.ProvisionAsync(user.Id, dto.Profile, ct));
    }
}
