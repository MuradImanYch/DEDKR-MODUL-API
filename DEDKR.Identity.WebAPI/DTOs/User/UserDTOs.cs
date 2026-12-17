using System.ComponentModel.DataAnnotations;

namespace DEDKR.Identity.WebAPI.DTOs.User;

public sealed class UserGetDTO
{
    public Guid Id { get; set; }
    public string Username { get; set; } = "";
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public bool Enabled { get; set; }
    public bool EmailVerified { get; set; }
    public string[] RequiredActions { get; set; } = [];
    public string? ServiceAccountClientId { get; set; }
}

public sealed class UserStoreDTO
{
    [Required, RegularExpression("^[A-Z0-9]{7}$")] public string Fin { get; set; } = null!;
    [Required, StringLength(100, MinimumLength = 3)] public string Username { get; set; } = null!;
    [Required, StringLength(100)] public string FirstName { get; set; } = null!;
    [Required, StringLength(100)] public string LastName { get; set; } = null!;
    [Required, EmailAddress, StringLength(255)] public string Email { get; set; } = null!;
    [Required, StringLength(128, MinimumLength = 12)] public string TemporaryPassword { get; set; } = null!;
    public bool Enabled { get; set; } = true;
}

public sealed class UserUpdateDTO
{
    [Required, StringLength(100)] public string FirstName { get; set; } = null!;
    [Required, StringLength(100)] public string LastName { get; set; } = null!;
    [Required, EmailAddress, StringLength(255)] public string Email { get; set; } = null!;
    [Required] public bool? Enabled { get; set; }
}

public sealed class UserPasswordDTO
{
    [Required, StringLength(128, MinimumLength = 12)] public string TemporaryPassword { get; set; } = null!;
}
