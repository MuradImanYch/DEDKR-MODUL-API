using DEDKR.Identity.WebAPI.Common.Repositories.Abstracts;
using OutboxM = DEDKR.Identity.WebAPI.Entities.OutboxMessage;

namespace DEDKR.Identity.WebAPI.Repositories.Abstracts.OutboxMessage
{
    public interface IOutboxMessageReadRepository
        : IReadRepository<OutboxM, Guid, DateTimeOffset>
    {
        Task<OutboxM?> GetNextPendingMessageAsync(
            CancellationToken cancellationToken);
    }
}
