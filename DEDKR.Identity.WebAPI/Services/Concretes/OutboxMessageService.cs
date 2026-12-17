using DEDKR.Identity.WebAPI.Entities;
using DEDKR.Identity.WebAPI.Enums;
using DEDKR.Identity.WebAPI.Repositories.Abstracts.OutboxMessage;
using DEDKR.Identity.WebAPI.Services.Abstracts;

namespace DEDKR.Identity.WebAPI.Services.Concretes
{
    public sealed class OutboxMessageService(
        IOutboxMessageReadRepository readRepository,
        IOutboxMessageWriteRepository writeRepository,
        ICurrentUserService currentUserService)
        : IOutboxMessageService
    {
        public async Task EnqueueAsync(
            Application application,
            ApplicationOperation operation,
            CancellationToken cancellationToken)
        {
            DateTimeOffset now = DateTimeOffset.UtcNow;

            OutboxMessage message = new()
            {
                Uid = Guid.NewGuid(),

                ApplicationId = application.Uid,

                ApplicationVersion = application.Version,

                Operation = operation,

                RetryCount = 0,

                NextRetryAt = now,

                CreatedAt = now,

                CreatedBy = currentUserService.Uid,

                IsDeleted = false
            };

            await writeRepository.AddAsync(
                entity: message,
                cancellationToken: cancellationToken);
        }

        public Task<OutboxMessage?> GetNextAsync(
            CancellationToken cancellationToken)
        {
            return readRepository.GetNextPendingMessageAsync(
                cancellationToken);
        }

        public void MarkAsProcessed(
            OutboxMessage message)
        {
            message.ProcessedAt = DateTimeOffset.UtcNow;

            message.LastModifiedAt = DateTimeOffset.UtcNow;

            message.Error = null;
        }

        public void MarkAsFailed(
            OutboxMessage message,
            string error)
        {
            message.RetryCount++;

            double delay = Math.Min(
                5 * Math.Pow(
                    2,
                    Math.Min(message.RetryCount - 1, 20)),
                300);

            message.NextRetryAt =
                DateTimeOffset.UtcNow.AddSeconds(delay);

            message.LastModifiedAt = DateTimeOffset.UtcNow;

            message.Error = error;
        }
    }
}