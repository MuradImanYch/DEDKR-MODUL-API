using System.ComponentModel.DataAnnotations;
namespace DEDKR.Identity.WebAPI.DTOs.Role;
public sealed class RoleStoreDTO
{
    [Required, StringLength(100), RegularExpression(@"^[a-z][a-z0-9_-]*$")] public string Name { get; set; } = null!;
    [StringLength(255)] public string? Description { get; set; }
}

public sealed class RoleUpdateDTO
{
    [StringLength(255)] public string? Description { get; set; }
}
