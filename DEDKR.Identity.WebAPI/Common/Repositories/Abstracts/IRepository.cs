using DEDKR.Identity.WebAPI.Common.Entities;

namespace DEDKR.Identity.WebAPI.Common.Repositories.Abstracts
{
    public interface IRepository<TEntity, TKey, TDate>
        where TEntity : BaseEntity<TKey, TDate>
        where TKey : struct
        where TDate : struct
    {

    }
}
