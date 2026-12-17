using DEDKR.Identity.WebAPI.DTOs.Application;

namespace DEDKR.Identity.WebAPI.Services.Abstracts
{
    public interface IApplicationService
    {
        Task<ApplicationGetDTO> StoreAsync(
            ApplicationStoreDTO dto,
            CancellationToken cancellationToken);

        Task<ApplicationGetDTO> UpdateAsync(
            Guid uid,
            ApplicationUpdateDTO dto,
            CancellationToken cancellationToken);

        Task DeleteAsync(
            Guid uid,
            CancellationToken cancellationToken);

        Task<ApplicationGetDTO?> GetByUidAsync(
            Guid uid,
            CancellationToken cancellationToken);

        Task<List<ApplicationGetDTO>> GetAllAsync(
            CancellationToken cancellationToken);

        Task<List<ApplicationOptionDTO>> GetOptionsAsync(
            CancellationToken cancellationToken);

        Task<List<ApplicationGetDTO>> GetMyApplicationsAsync(
            CancellationToken cancellationToken);

        Task<ApplicationGetDTO> ImportAsync(
        string clientId,
        CancellationToken cancellationToken);

        Task<ApplicationGetDTO> AdoptAsync(
            Guid uid,
            CancellationToken cancellationToken);
    }
}
