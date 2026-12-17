using DEDKR.Identity.WebAPI.Common.Security;
using DEDKR.Identity.WebAPI.DTOs.Auth;
using DEDKR.Identity.WebAPI.Services.Abstracts;
using System.Security.Claims;
using System.Text.Json;

namespace DEDKR.Identity.WebAPI.Services.Concretes
{
    public sealed class CurrentUserService(
        IHttpContextAccessor httpContextAccessor)
        : ICurrentUserService
    {
        private ClaimsPrincipal? User =>
            httpContextAccessor.HttpContext?.User;

        public bool IsAuthenticated =>
            User?.Identity?.IsAuthenticated == true;

        public Guid? Uid =>
            Guid.TryParse(
                GetClaim("sub"),
                out Guid uid)
                    ? uid
                    : null;

        public string? Username =>
            GetClaim("preferred_username");

        public string[] Apps =>
            GetClaims("apps").Concat(Permissions.Where(p => p.EndsWith(".access", StringComparison.Ordinal)).Select(p => p[..^7])).Concat(IdentityClaims.ClientRoles(User).GetValueOrDefault("dedkr-apps") ?? []).Distinct(StringComparer.Ordinal).ToArray();

        public Dictionary<string, string[]> Roles =>
            GetRoles();

        public string[] Permissions =>
            GetClaims("permissions");

        public CurrentUserDTO GetCurrentUser()
        {
            if (!IsAuthenticated || !Uid.HasValue)
            {
                throw new UnauthorizedAccessException(
                    "İstifadəçi autentifikasiya olunmayıb.");
            }

            return new CurrentUserDTO
            {
                Uid = Uid.Value,

                Username = Username ?? string.Empty,

                FirstName = GetClaim("given_name"),

                LastName = GetClaim("family_name"),

                FullName = GetClaim("name"),

                Email = GetClaim("email"),

                EmailVerified = bool.TryParse(
                    GetClaim("email_verified"),
                    out bool verified) && verified,

                SessionId = GetClaim("sid")
                    ?? GetClaim("session_state"),

                Apps = Apps,

                Roles = Roles,

                Permissions = Permissions
            };
        }

        private string? GetClaim(string claimType)
        {
            return User?.FindFirst(claimType)?.Value;
        }

        private string[] GetClaims(string claimType)
        {
            return IdentityClaims.Read(User, claimType);
        }

        private Dictionary<string, string[]> GetRoles()
        {
            string? roles = GetClaim("roles");

            if (string.IsNullOrWhiteSpace(roles))
            {
                return IdentityClaims.ClientRoles(User);
            }

            try
            {
                return JsonSerializer
                    .Deserialize<Dictionary<string, string[]>>(
                        roles) ?? [];
            }
            catch (JsonException)
            {
                return IdentityClaims.ClientRoles(User);
            }
        }
    }
}
