using DEDKR.Identity.WebAPI.Common.Security;
using DEDKR.Identity.WebAPI.Common.UnitOfWorks.Abstracts;
using DEDKR.Identity.WebAPI.Entities;
using DEDKR.Identity.WebAPI.Enums;
using DEDKR.Identity.WebAPI.Mappings;
using DEDKR.Identity.WebAPI.Repositories.Abstracts;
using DEDKR.Identity.WebAPI.Services.Abstracts;

namespace DEDKR.Identity.WebAPI.Services.Concretes
{
    public sealed class ApplicationSynchronizationService(
        IApplicationReadRepository applicationReadRepository,
        IOutboxMessageService outboxMessageService,
        IKeycloakService keycloakService,
        ApplicationProvisioningService provisioning,
        IUnitOfWork unitOfWork,
        ILogger<ApplicationSynchronizationService> logger)
        : IApplicationSynchronizationService
    {
        public async Task<bool> ProcessNextAsync(
            CancellationToken cancellationToken)
        {
            var message =
                await outboxMessageService.GetNextAsync(
                    cancellationToken);

            if (message is null)
                return false;

            var application =
                await applicationReadRepository
                    .GetIncludingDeletedAsync(
                        uid: message.ApplicationId,
                        isTracking: true,
                        cancellationToken: cancellationToken);
            if (application is null)
            {
                logger.LogError("Orphan outbox message {MessageId}", message.Uid);
                outboxMessageService.MarkAsFailed(message, "Application not found.");
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return true;
            }

            if (message.ApplicationVersion < application.Version ||
                (application.SynchronizationStatus == SynchronizationStatus.Synchronized &&
                application.SynchronizedVersion >= message.ApplicationVersion))
            {
                outboxMessageService.MarkAsProcessed(
                    message);

                await unitOfWork.SaveChangesAsync(
                    cancellationToken);

                return true;
            }

            try
            {
                if (ProtectedClients.IsProtected(application.ClientId) || ProtectedClients.IsProtected(application.Code) || application.ClientId is "parcel-neighbors" or "digital-archive")
                    throw new InvalidOperationException("Protected client.");

                if (message.Operation == ApplicationOperation.Adopt)
                {
                    await AdoptAsync(
                        application,
                        cancellationToken);
                }
                else
                {
                    await SynchronizeAsync(
                        application,
                        cancellationToken);
                }

                if (!application.IsDeleted)
                    await provisioning.EnsureAsync(application, cancellationToken);

                application.SynchronizationStatus =
                    SynchronizationStatus.Synchronized;

                application.SynchronizedVersion =
                    application.Version;

                application.LastSynchronizedAt =
                    DateTimeOffset.UtcNow;

                application.SynchronizationError = null;

                outboxMessageService.MarkAsProcessed(
                    message);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                application.SynchronizationStatus =
                message.Operation == ApplicationOperation.Adopt
                    ? SynchronizationStatus.AdoptionPending
                    : SynchronizationStatus.Failed;

                application.SynchronizationError = exception switch
                {
                    KeycloakAdminException e => $"Keycloak Admin REST: {(int)e.UpstreamStatus}.",
                    HttpRequestException e when e.StatusCode.HasValue => $"Keycloak HTTP: {(int)e.StatusCode.Value}.",
                    ManagementForbiddenException => "Unsafe composite or foreign role.",
                    InvalidOperationException => "Client ownership, configuration or synchronization state is invalid.",
                    _ => "Keycloak synchronization failed. See server logs."
                };

                outboxMessageService.MarkAsFailed(
                    message,
                    application.SynchronizationError);

                logger.LogError(
                    exception,
                    "Application {ApplicationId} synchronization failed.",
                    application.Uid);
            }

            await unitOfWork.SaveChangesAsync(
                cancellationToken);

            return true;
        }

        private async Task AdoptAsync(
    Application application,
    CancellationToken cancellationToken)
        {
            if (application.IsDeleted ||
                application.SynchronizationStatus !=
                    SynchronizationStatus.AdoptionPending ||
                !application.KeycloakClientId.HasValue)
            {
                throw new InvalidOperationException(
                    "Invalid application adoption state.");
            }

            var client =
                await keycloakService.AdoptClientAsync(
                    application.KeycloakClientId.Value,
                    application.ClientId,
                    application.Uid,
                    cancellationToken);

            application.Name =
                string.IsNullOrWhiteSpace(client.Name)
                    ? client.ClientId
                    : client.Name;

            application.Description = client.Description;

            application.RootUrl = client.RootUrl;

            application.BaseUrl =
                client.BaseUrl ?? string.Empty;

            application.AdminUrl = client.AdminUrl;

            application.RedirectUris =
                client.RedirectUris ?? [];

            application.WebOrigins =
                client.WebOrigins ?? [];

            application.IsEnabled = client.Enabled;

            application.IsVisible = false;
        }

        private async Task SynchronizeAsync(
            Application application,
            CancellationToken cancellationToken)
        {
            var client = application.KeycloakClientId.HasValue
                ? await keycloakService.GetClientByIdAsync(
                    application.KeycloakClientId.Value,
                    cancellationToken)
                : null;

            client ??= await keycloakService
                .GetClientByClientIdAsync(
                    application.ClientId,
                    cancellationToken);

            if (client is not null)
            {
                bool owned =
                    client.Attributes is not null &&
                    client.Attributes.TryGetValue(
                        "dedkr.application.id",
                        out string? owner) &&
                    Guid.TryParse(owner, out Guid ownerId) &&
                    ownerId == application.Uid;

                if (!owned || client.ClientId != application.ClientId)
                {
                    throw new InvalidOperationException(
                        "Keycloak client ownership mismatch.");
                }
            }

            if (application.IsDeleted)
            {
                if (client is not null)
                {
                    await keycloakService.DeleteClientAsync(
                        client.Id,
                        cancellationToken);
                }

                return;
            }

            var dto = application.ToClientDTO();

            if (client is null)
            {
                application.KeycloakClientId =
                    await keycloakService.CreateClientAsync(
                        dto,
                        cancellationToken);

                return;
            }

            await keycloakService.UpdateClientAsync(
                client.Id,
                dto,
                cancellationToken);

            application.KeycloakClientId = client.Id;
        }
    }
}
