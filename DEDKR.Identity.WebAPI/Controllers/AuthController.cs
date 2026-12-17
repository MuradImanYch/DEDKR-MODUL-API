using DEDKR.Identity.WebAPI.Services.Abstracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DEDKR.Identity.WebAPI.Controllers
{
    [ApiController]
    [Route("api/v1/auth")]
    public sealed class AuthController(
        ICurrentUserService currentUserService)
        : ControllerBase
    {

        [Authorize]
        [HttpGet("me")]
        public IActionResult Me()
        {
            return Ok(
                currentUserService.GetCurrentUser());
        }
    }
}
