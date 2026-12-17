using DEDKR.Identity.WebAPI.DTOs.User;
namespace DEDKR.Identity.WebAPI.Services.Abstracts;
public interface IUserManagementService
{
    Task<UserGetDTO[]> GetAllAsync(string? search, int first, int max, CancellationToken ct);
    Task<UserGetDTO> GetAsync(Guid uid, CancellationToken ct);
    Task StoreAsync(UserStoreDTO dto, CancellationToken ct);
    Task UpdateAsync(Guid uid, UserUpdateDTO dto, CancellationToken ct);
    Task ResetPasswordAsync(Guid uid, UserPasswordDTO dto, CancellationToken ct);
    Task LogoutAsync(Guid uid, CancellationToken ct);
    Task DeleteAsync(Guid uid, CancellationToken ct);
}
