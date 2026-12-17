using DEDKR.Identity.WebAPI.Common.UnitOfWorks.Concretes;
using DEDKR.Identity.WebAPI.Data.Contexts;
using DEDKR.Identity.WebAPI.Services.Abstracts;

namespace DEDKR.Identity.WebAPI.Workers
{
    public sealed class ApplicationSynchronizationWorker(
       IServiceScopeFactory serviceScopeFactory,
       ILogger<ApplicationSynchronizationWorker> logger)
       : BackgroundService
    {
        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                bool processed = false;

                try
                {
                    using IServiceScope scope =
                        serviceScopeFactory.CreateScope();

                    await using var syncLock = new WorkerDatabaseLock(scope.ServiceProvider.GetRequiredService<IdentityDbContext>());

                    if (await syncLock.TryAcquireAsync(stoppingToken))
                    {
                    var service = scope.ServiceProvider
                        .GetRequiredService<
                            IApplicationSynchronizationService>();

                    processed = await service.ProcessNextAsync(
                        stoppingToken);
                    }
                }
                catch (OperationCanceledException)
                    when (stoppingToken.IsCancellationRequested)
                {
                    break;
                }
                catch (Exception exception)
                {
                    logger.LogError(
                        exception,
                        "Synchronization worker failed.");
                }

                if (!processed)
                {
                    await Task.Delay(
                        TimeSpan.FromSeconds(2),
                        stoppingToken);
                }
            }
        }
    }
}
