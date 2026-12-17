using DEDKR.Identity.WebAPI.Common.Entities;
using System.Linq.Expressions;

namespace DEDKR.Identity.WebAPI.Common.Repositories.Abstracts
{
    public interface IReadRepository<TEntity, TKey, TDate>
        : IRepository<TEntity, TKey, TDate>
        where TEntity : BaseEntity<TKey, TDate>
        where TKey : struct
        where TDate : struct
    {
        TEntity? GetByUid(TKey uid, bool isTracking);
        Task<TEntity?> GetByUidAsync(TKey uid,
            bool isTracking, CancellationToken cancellationToken);

        IQueryable<TEntity> GetAllAsQueryable(bool isTracking);

        List<TEntity> GetAllAsList(bool isTracking);

        Task<List<TEntity>> GetAllAsListAsync(
            bool isTracking, CancellationToken cancellationToken);

        TEntity? GetByCondition(Expression<Func<TEntity, bool>> predicate,
            bool isTracking);

        Task<TEntity?> GetByConditionAsync(
            Expression<Func<TEntity, bool>> predicate,
            bool isTracking, CancellationToken cancellationToken);

        IQueryable<TEntity> GetWhereAsQueryable(
            Expression<Func<TEntity, bool>> predicate,
            bool isTracking);

        List<TEntity> GetWhereAsList(
            Expression<Func<TEntity, bool>> predicate,
            bool isTracking);

        Task<List<TEntity>> GetWhereAsListAsync(
            Expression<Func<TEntity, bool>> predicate,
            bool isTracking, CancellationToken cancellationToken);

        int Count();

        Task<int> CountAsync(CancellationToken cancellationToken);

        int CountWhere(Expression<Func<TEntity, bool>> predicate);

        Task<int> CountWhereAsync(
            Expression<Func<TEntity, bool>> predicate,
            CancellationToken cancellationToken);

        bool Exist(Expression<Func<TEntity, bool>> predicate);

        Task<bool> ExistAsync(
            Expression<Func<TEntity, bool>> predicate,
            CancellationToken cancellationToken);

        List<TEntity> GetByUidsAsList(IEnumerable<TKey> uids,
            bool isTracking);

        Task<List<TEntity>> GetByUidsAsListAsync(
            IEnumerable<TKey> uids, bool isTracking,
            CancellationToken cancellationToken);

        IQueryable<TEntity> GetByUidsAsQueryable(
            IEnumerable<TKey> uids, bool isTracking);

        IQueryable<TResult> SelectAsQueryable<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            bool isTracking = false);

        List<TResult> SelectAsList<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            bool isTracking = false);

        Task<List<TResult>> SelectAsListAsync<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            CancellationToken cancellationToken, bool isTracking = false);
    }
}
