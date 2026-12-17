using DEDKR.Identity.WebAPI.Common.UnitOfWorks.Abstracts;
using DEDKR.Identity.WebAPI.Data.Contexts;

namespace DEDKR.Identity.WebAPI.Common.UnitOfWorks.Concretes
{
    public sealed class UnitOfWork(
        IdentityDbContext identityDbContext)
        : IUnitOfWork
    {
        public int SaveChanges()
        {
            return identityDbContext.SaveChanges();
        }

        public async Task<int> SaveChangesAsync(
            CancellationToken cancellationToken)
        {
            return await identityDbContext.SaveChangesAsync(
                cancellationToken: cancellationToken);
        }
    }
}
