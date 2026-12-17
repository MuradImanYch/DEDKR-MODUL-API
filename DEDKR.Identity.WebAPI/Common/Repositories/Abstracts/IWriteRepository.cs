using DEDKR.Identity.WebAPI.Common.Entities;

namespace DEDKR.Identity.WebAPI.Common.Repositories.Abstracts
{
    public interface IWriteRepository<TEntity, TKey, TDate>
        : IRepository<TEntity, TKey, TDate>
        where TEntity : BaseEntity<TKey, TDate>
        where TKey : struct
        where TDate : struct
    {
        TEntity Add(TEntity entity);

        Task<TEntity> AddAsync(
            TEntity entity,
            CancellationToken cancellationToken);

        void AddRange(IEnumerable<TEntity> entities);

        Task AddRangeAsync(
            IEnumerable<TEntity> entities,
            CancellationToken cancellationToken);

        TEntity Update(TEntity entity);

        void UpdateRange(IEnumerable<TEntity> entities);

        void Remove(TEntity entity);

        void RemoveRange(IEnumerable<TEntity> entities);
    }
}
