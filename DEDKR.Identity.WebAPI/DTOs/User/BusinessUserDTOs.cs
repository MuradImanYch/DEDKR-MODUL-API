using System.ComponentModel.DataAnnotations;
namespace DEDKR.Identity.WebAPI.DTOs.User;
public sealed class BusinessAssignmentDTO
{
    [Required] public string ClientId { get; set; } = "";
    [Required] public string Role { get; set; } = "";
    [Range(1, long.MaxValue)] public long RegOfficeId { get; set; }
}
public sealed class BusinessProfileDTO
{
    [Range(1, int.MaxValue)] public long? ExistingUserId { get; set; }
    [Required, RegularExpression("^[A-Z0-9]{7}$")] public string Fin { get; set; } = "";
    [Required, StringLength(200)] public string FullName { get; set; } = "";
    [Range(1, long.MaxValue)] public long AssignmentId { get; set; }
    [Range(1, long.MaxValue)] public long? ManagerUserId { get; set; }
    [StringLength(50)] public string? RegionCode { get; set; }
    [Required, MaxLength(2)] public BusinessAssignmentDTO[] Applications { get; set; } = [];
    public bool Enabled { get; set; } = true;
}
public sealed class BusinessUserCreateDTO
{
    [Required] public UserStoreDTO Account { get; set; } = null!;
    [Required] public BusinessProfileDTO Profile { get; set; } = null!;
}
