namespace DEDKR.Identity.WebAPI.DTOs.Auth
{
    public class CurrentUserDTO
    {
        public Guid Uid { get; set; }

        public string Username { get; set; } = null!;

        public string? FirstName { get; set; }

        public string? LastName { get; set; }

        public string? FullName { get; set; }

        public string? Email { get; set; }

        public bool EmailVerified { get; set; }

        public string? SessionId { get; set; }

        public string[] Apps { get; set; } = [];

        public Dictionary<string, string[]> Roles { get; set; } = [];

        public string[] Permissions { get; set; } = [];
    }
}
