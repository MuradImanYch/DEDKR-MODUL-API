using DEDKR.Identity.WebAPI.Common.Repositories.Concretes;
using DEDKR.Identity.WebAPI.Data.Contexts;
using DEDKR.Identity.WebAPI.Repositories.Abstracts.Application;
using App = DEDKR.Identity.WebAPI.Entities.Application;

namespace DEDKR.Identity.WebAPI.Repositories.Concretes.Application
{
    public sealed class ApplicationWriteRepository
        : WriteRepository<App, Guid, DateTimeOffset>,
        IApplicationWriteRepository
    {
        public ApplicationWriteRepository(
            IdentityDbContext identityDbContext)
            : base(dbContext: identityDbContext)
        {
        }
    }
}
