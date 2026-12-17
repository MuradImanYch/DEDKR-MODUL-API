using DEDKR.Identity.WebAPI.Common.Repositories.Concretes;
using DEDKR.Identity.WebAPI.Data.Contexts;
using DEDKR.Identity.WebAPI.Repositories.Abstracts.OutboxMessage;
using Microsoft.EntityFrameworkCore;
using OutboxM = DEDKR.Identity.WebAPI.Entities.OutboxMessage;

namespace DEDKR.Identity.WebAPI.Repositories.Concretes.OutboxMessage
{
    public sealed class OutboxMessageReadRepository
        : ReadRepository<OutboxM, Guid, DateTimeOffset>,
        IOutboxMessageReadRepository
    {
        public OutboxMessageReadRepository(
            IdentityDbContext identityDbContext)
            : base(dbContext: identityDbContext)
        {
        }

        public async Task<OutboxM?> GetNextPendingMessageAsync(
            CancellationToken cancellationToken)
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;

            return await Query(isTracking: true)
                .Where(entity =>
                    !entity.IsDeleted &&
                    entity.ProcessedAt == null &&
                    entity.RetryCount < 12 &&
                    entity.NextRetryAt <= now)
                .OrderBy(entity => entity.CreatedAt)
                .ThenBy(entity => entity.ApplicationVersion)
                .FirstOrDefaultAsync(
                    cancellationToken: cancellationToken);
        }
    }
}
