using DEDKR.Identity.WebAPI.Common.Repositories.Abstracts;
using OutboxM = DEDKR.Identity.WebAPI.Entities.OutboxMessage;

namespace DEDKR.Identity.WebAPI.Repositories.Abstracts.OutboxMessage
{
    public interface IOutboxMessageWriteRepository
        : IWriteRepository<OutboxM, Guid, DateTimeOffset>
    {
    }
}
