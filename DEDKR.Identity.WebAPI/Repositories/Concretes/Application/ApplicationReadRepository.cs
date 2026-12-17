using DEDKR.Identity.WebAPI.Common.Repositories.Concretes;
using DEDKR.Identity.WebAPI.Data.Contexts;
using DEDKR.Identity.WebAPI.Repositories.Abstracts;
using Microsoft.EntityFrameworkCore;
using App = DEDKR.Identity.WebAPI.Entities.Application;

namespace DEDKR.Identity.WebAPI.Repositories.Concretes
{
    public sealed class ApplicationReadRepository
        : ReadRepository<App, Guid, DateTimeOffset>,
        IApplicationReadRepository
    {
        public ApplicationReadRepository(
            IdentityDbContext identityDbContext)
            : base(dbContext: identityDbContext)
        {
        }

        public async Task<App?> GetIncludingDeletedAsync(
            Guid uid,
            bool isTracking,
            CancellationToken cancellationToken)
        {
            return await Query(isTracking: isTracking)
                .IgnoreQueryFilters()
                .SingleOrDefaultAsync(
                    predicate: entity => entity.Uid == uid,
                    cancellationToken: cancellationToken);
        }
    }
}