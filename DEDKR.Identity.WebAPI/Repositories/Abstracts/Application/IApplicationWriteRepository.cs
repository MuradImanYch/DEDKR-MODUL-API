using DEDKR.Identity.WebAPI.Common.Repositories.Abstracts;
using App = DEDKR.Identity.WebAPI.Entities.Application;

namespace DEDKR.Identity.WebAPI.Repositories.Abstracts.Application
{
    public interface IApplicationWriteRepository
        : IWriteRepository<App, Guid, DateTimeOffset>
    {
    }
}
