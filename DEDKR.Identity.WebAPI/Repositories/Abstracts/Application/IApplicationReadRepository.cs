using DEDKR.Identity.WebAPI.Common.Repositories.Abstracts;
using App = DEDKR.Identity.WebAPI.Entities.Application;

namespace DEDKR.Identity.WebAPI.Repositories.Abstracts
{
    public interface IApplicationReadRepository
        : IReadRepository<App, Guid, DateTimeOffset>
    {
        Task<App?> GetIncludingDeletedAsync(
            Guid uid,
            bool isTracking,
            CancellationToken cancellationToken);
    }
}