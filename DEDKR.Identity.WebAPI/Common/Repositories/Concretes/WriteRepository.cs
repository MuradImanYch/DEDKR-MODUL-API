using DEDKR.Identity.WebAPI.Common.Entities;
using DEDKR.Identity.WebAPI.Common.Repositories.Abstracts;
using Microsoft.EntityFrameworkCore;

namespace DEDKR.Identity.WebAPI.Common.Repositories.Concretes
{
    public class WriteRepository<TEntity, TKey, TDate>
        : Repository<TEntity, TKey, TDate>,
        IWriteRepository<TEntity, TKey, TDate>
        where TEntity : BaseEntity<TKey, TDate>
        where TKey : struct
        where TDate : struct
    {
        public WriteRepository(DbContext dbContext)
            : base(dbContext: dbContext) { }

        public virtual TEntity Add(TEntity entity)
        {
            return Table.Add(entity: entity).Entity;
        }

        public virtual async Task<TEntity> AddAsync(
            TEntity entity,
            CancellationToken cancellationToken)
        {
            var entry = await Table.AddAsync(entity: entity,
                cancellationToken: cancellationToken);

            return entry.Entity;
        }

        public virtual void AddRange(IEnumerable<TEntity> entities)
        {
            Table.AddRange(entities: entities);
        }

        public virtual Task AddRangeAsync(
            IEnumerable<TEntity> entities,
            CancellationToken cancellationToken)
        {
            return Table.AddRangeAsync(entities: entities,
                cancellationToken: cancellationToken);
        }

        public virtual TEntity Update(TEntity entity)
        {
            return Table.Update(entity: entity).Entity;
        }

        public virtual void UpdateRange(IEnumerable<TEntity> entities)
        {
            Table.UpdateRange(entities: entities);
        }

        public virtual void Remove(TEntity entity)
        {
            Table.Remove(entity: entity);
        }

        public virtual void RemoveRange(IEnumerable<TEntity> entities)
        {
            Table.RemoveRange(entities: entities);
        }
    }
}
