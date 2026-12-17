namespace DEDKR.Identity.WebAPI.Common.UnitOfWorks.Abstracts
{
    public interface IUnitOfWork
    {
        int SaveChanges();

        Task<int> SaveChangesAsync(
            CancellationToken cancellationToken);
    }
}
