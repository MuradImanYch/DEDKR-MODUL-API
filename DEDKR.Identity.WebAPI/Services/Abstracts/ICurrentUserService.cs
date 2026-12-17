using DEDKR.Identity.WebAPI.DTOs.Auth;

namespace DEDKR.Identity.WebAPI.Services.Abstracts
{
    public interface ICurrentUserService
    {
        bool IsAuthenticated { get; }

        Guid? Uid { get; }

        string? Username { get; }

        string[] Apps { get; }

        Dictionary<string, string[]> Roles { get; }

        string[] Permissions { get; }

        CurrentUserDTO GetCurrentUser();
    }
}
