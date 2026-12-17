namespace DEDKR.Identity.WebAPI.DTOs.Keycloak;
public sealed class KeycloakRoleDTO
{
    public string Id { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public bool Composite { get; set; }
    public bool ClientRole { get; set; }
    public string? ContainerId { get; set; }
}
