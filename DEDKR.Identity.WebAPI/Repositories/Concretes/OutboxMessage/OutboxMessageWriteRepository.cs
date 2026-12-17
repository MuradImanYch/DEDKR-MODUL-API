using DEDKR.Identity.WebAPI.Common.Repositories.Concretes;
using DEDKR.Identity.WebAPI.Data.Contexts;
using DEDKR.Identity.WebAPI.Repositories.Abstracts.OutboxMessage;
using OutboxM = DEDKR.Identity.WebAPI.Entities.OutboxMessage;

namespace DEDKR.Identity.WebAPI.Repositories.Concretes.OutboxMessage
{
    public class OutboxMessageWriteRepository
        : WriteRepository<OutboxM, Guid, DateTimeOffset>,
        IOutboxMessageWriteRepository
    {
        public OutboxMessageWriteRepository(
            IdentityDbContext identityDbContext)
            : base(dbContext: identityDbContext)
        {
        }
    }
}
