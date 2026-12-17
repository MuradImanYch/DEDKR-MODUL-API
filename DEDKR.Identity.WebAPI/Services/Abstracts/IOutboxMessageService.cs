using DEDKR.Identity.WebAPI.Entities;
using DEDKR.Identity.WebAPI.Enums;

namespace DEDKR.Identity.WebAPI.Services.Abstracts
{
    public interface IOutboxMessageService
    {
        Task EnqueueAsync(
            Application application,
            ApplicationOperation operation,
            CancellationToken cancellationToken);

        Task<OutboxMessage?> GetNextAsync(
            CancellationToken cancellationToken);

        void MarkAsProcessed(
            OutboxMessage message);

        void MarkAsFailed(
            OutboxMessage message,
            string error);
    }
}
