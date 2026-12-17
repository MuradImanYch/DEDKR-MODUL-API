using DEDKR.Identity.WebAPI.Common.Entities;
using DEDKR.Identity.WebAPI.Common.Repositories.Abstracts;
using Microsoft.EntityFrameworkCore;

namespace DEDKR.Identity.WebAPI.Common.Repositories.Concretes
{
    public abstract class Repository<TEntity, TKey, TDate>
        : IRepository<TEntity, TKey, TDate>
        where TEntity : BaseEntity<TKey, TDate>
        where TKey : struct
        where TDate : struct
    {
        protected readonly DbContext DbContext;

        protected DbSet<TEntity> Table => DbContext.Set<TEntity>();

        protected Repository(DbContext dbContext)
        {
            DbContext = dbContext;
        }

        protected IQueryable<TEntity> Query(bool isTracking)
            => isTracking
            ? Table
            : Table.AsNoTracking();
    }
}
