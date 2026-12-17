using DEDKR.Identity.WebAPI.Common.Entities;
using DEDKR.Identity.WebAPI.Common.Repositories.Abstracts;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;

namespace DEDKR.Identity.WebAPI.Common.Repositories.Concretes
{
    public class ReadRepository<TEntity, TKey, TDate>
        : Repository<TEntity, TKey, TDate>,
        IReadRepository<TEntity, TKey, TDate>
        where TEntity : BaseEntity<TKey, TDate>
        where TKey : struct
        where TDate : struct
    {
        public ReadRepository(DbContext dbContext)
             : base(dbContext: dbContext) { }

        public virtual TEntity? GetByUid(TKey uid, bool isTracking)
        {
            return Query(isTracking: isTracking)
                .SingleOrDefault(predicate: (entity)
                => entity.Uid.Equals(uid));
        }

        public virtual async Task<TEntity?> GetByUidAsync(TKey uid,
            bool isTracking, CancellationToken cancellationToken)
        {
            return await Query(isTracking: isTracking)
                .SingleOrDefaultAsync(predicate: (entity)
                => entity.Uid.Equals(uid), cancellationToken: cancellationToken);
        }

        public virtual IQueryable<TEntity> GetAllAsQueryable(bool isTracking)
        {
            return Query(isTracking: isTracking);
        }

        public virtual List<TEntity> GetAllAsList(bool isTracking)
        {
            return Query(isTracking: isTracking).ToList();
        }

        public virtual async Task<List<TEntity>> GetAllAsListAsync(
            bool isTracking, CancellationToken cancellationToken)
        {
            return await Query(isTracking: isTracking)
                .ToListAsync(cancellationToken: cancellationToken);
        }

        public virtual TEntity? GetByCondition(Expression<Func<TEntity, bool>> predicate,
            bool isTracking)
        {
            return Query(isTracking: isTracking)
                .FirstOrDefault(predicate: predicate);
        }

        public virtual async Task<TEntity?> GetByConditionAsync(
            Expression<Func<TEntity, bool>> predicate,
            bool isTracking, CancellationToken cancellationToken)
        {
            return await Query(isTracking: isTracking)
                .FirstOrDefaultAsync(predicate: predicate,
                cancellationToken: cancellationToken);
        }

        public virtual IQueryable<TEntity> GetWhereAsQueryable(
            Expression<Func<TEntity, bool>> predicate,
            bool isTracking)
        {
            return Query(isTracking: isTracking)
                .Where(predicate: predicate);
        }

        public virtual List<TEntity> GetWhereAsList(
            Expression<Func<TEntity, bool>> predicate,
            bool isTracking)
        {
            return Query(isTracking: isTracking)
                .Where(predicate: predicate)
                .ToList();
        }

        public virtual async Task<List<TEntity>> GetWhereAsListAsync(
            Expression<Func<TEntity, bool>> predicate,
            bool isTracking, CancellationToken cancellationToken)
        {
            return
                await Query(isTracking: isTracking)
                .Where(predicate: predicate)
                .ToListAsync(cancellationToken: cancellationToken);
        }

        public virtual int Count()
        {
            return Query(isTracking: false).Count();
        }

        public virtual async Task<int> CountAsync(CancellationToken cancellationToken)
        {
            return await Query(isTracking: false)
                .CountAsync(cancellationToken: cancellationToken);
        }

        public virtual int CountWhere(Expression<Func<TEntity, bool>> predicate)
        {
            return
                Query(isTracking: false)
                .Count(predicate: predicate);
        }

        public virtual async Task<int> CountWhereAsync(
            Expression<Func<TEntity, bool>> predicate,
            CancellationToken cancellationToken)
        {
            return
                await Query(isTracking: false)
                .CountAsync(predicate: predicate,
                cancellationToken: cancellationToken);
        }

        public virtual bool Exist(Expression<Func<TEntity, bool>> predicate)
        {
            return
                Query(isTracking: false)
                .Any(predicate: predicate);
        }

        public virtual async Task<bool> ExistAsync(
            Expression<Func<TEntity, bool>> predicate,
            CancellationToken cancellationToken)
        {
            return
                await Query(isTracking: false)
                .AnyAsync(predicate: predicate,
                cancellationToken: cancellationToken);
        }

        public virtual List<TEntity> GetByUidsAsList(IEnumerable<TKey> uids,
            bool isTracking)
        {
            return
                Query(isTracking: isTracking)
                .Where(predicate: (entity)
                => uids.Contains(entity.Uid))
                .ToList();
        }

        public virtual async Task<List<TEntity>> GetByUidsAsListAsync(
            IEnumerable<TKey> uids, bool isTracking,
            CancellationToken cancellationToken)
        {
            return await Query(isTracking: isTracking)
                .Where(predicate: (entity)
                => uids.Contains(entity.Uid))
                .ToListAsync(cancellationToken: cancellationToken);
        }

        public virtual IQueryable<TEntity> GetByUidsAsQueryable(
            IEnumerable<TKey> uids, bool isTracking)
        {
            return Query(isTracking: isTracking)
                .Where(predicate: (entity)
                => uids.Contains(entity.Uid));
        }

        public virtual IQueryable<TResult> SelectAsQueryable<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            bool isTracking = false)
        {
            return
                Query(isTracking: isTracking)
                .Select(selector: selector);
        }

        public virtual List<TResult> SelectAsList<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            bool isTracking = false)
        {
            return
                Query(isTracking: isTracking)
                .Select(selector: selector)
                .ToList();
        }

        public virtual async Task<List<TResult>> SelectAsListAsync<TResult>(
            Expression<Func<TEntity, TResult>> selector,
            CancellationToken cancellationToken, bool isTracking = false)
        {
            return await
                Query(isTracking: isTracking)
                .Select(selector: selector)
                .ToListAsync(cancellationToken: cancellationToken);
        }
    }
}
