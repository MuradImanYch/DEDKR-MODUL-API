namespace DEDKR.Identity.WebAPI.Services.Abstracts
{
    public interface IApplicationSynchronizationService
    {
        Task<bool> ProcessNextAsync(
            CancellationToken cancellationToken);
    }
}
