using System.ComponentModel.DataAnnotations;
using DEDKR.Identity.WebAPI.DTOs.User;
using DEDKR.Identity.WebAPI.Services.Abstracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DEDKR.Identity.WebAPI.Controllers;

[ApiController, Authorize(Policy = "ManageUsers"), Route("api/v1/users")]
public sealed class UsersController(IUserManagementService service) : ControllerBase
{
    [HttpGet("show-all")]
    public async Task<IActionResult> GetAll([FromQuery, MaxLength(255)] string? search, CancellationToken ct, [FromQuery, Range(0, int.MaxValue)] int first = 0, [FromQuery, Range(1, 100)] int max = 50) => Ok(await service.GetAllAsync(search, first, max, ct));
    [HttpGet("show/{uid:guid}")]
    public async Task<IActionResult> Get(Guid uid, CancellationToken ct) => Ok(await service.GetAsync(uid, ct));
    [HttpPost("store")]
    public async Task<IActionResult> Store(UserStoreDTO dto, CancellationToken ct) { await service.StoreAsync(dto, ct); return StatusCode(201); }
    [HttpPut("update/{uid:guid}")]
    public async Task<IActionResult> Update(Guid uid, UserUpdateDTO dto, CancellationToken ct) { await service.UpdateAsync(uid, dto, ct); return NoContent(); }
    [HttpPut("reset-password/{uid:guid}")]
    public async Task<IActionResult> Reset(Guid uid, UserPasswordDTO dto, CancellationToken ct) { await service.ResetPasswordAsync(uid, dto, ct); return NoContent(); }
    [HttpPost("logout/{uid:guid}")]
    public async Task<IActionResult> Logout(Guid uid, CancellationToken ct) { await service.LogoutAsync(uid, ct); return NoContent(); }
    [HttpDelete("destroy/{uid:guid}")]
    public async Task<IActionResult> Delete(Guid uid, CancellationToken ct) { await service.DeleteAsync(uid, ct); return NoContent(); }
}
