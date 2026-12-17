using DEDKR.Identity.WebAPI.Common.Security;
using DEDKR.Identity.WebAPI.Common.UnitOfWorks.Abstracts;
using DEDKR.Identity.WebAPI.DTOs.Application;
using DEDKR.Identity.WebAPI.Entities;
using DEDKR.Identity.WebAPI.Enums;
using DEDKR.Identity.WebAPI.Mappings;
using DEDKR.Identity.WebAPI.Repositories.Abstracts;
using DEDKR.Identity.WebAPI.Repositories.Abstracts.Application;
using DEDKR.Identity.WebAPI.Services.Abstracts;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace DEDKR.Identity.WebAPI.Services.Concretes
{
    public sealed class ApplicationService(
        IApplicationReadRepository readRepository,
        IApplicationWriteRepository writeRepository,
        IOutboxMessageService outboxMessageService,
        ICurrentUserService currentUserService,
        IUnitOfWork unitOfWork,
        IWebHostEnvironment environment,
        IKeycloakService keycloakService,
        IConfiguration configuration)
        : IApplicationService
    {
        private static bool SharedModule(string id) => id is "parcel-neighbors" or "digital-archive";


        public async Task<ApplicationGetDTO> StoreAsync(
            ApplicationStoreDTO dto,
            CancellationToken cancellationToken)
        {
            if (ProtectedClients.IsProtected(dto.ClientId) || ProtectedClients.IsProtected(dto.Code) || SharedModule(dto.ClientId) || SharedModule(dto.Code))
                throw new ArgumentException("Sistem Client ID və ya Code istifadə edilə bilməz.");

            bool exists = await readRepository.ExistAsync(
                predicate: entity =>
                    entity.Code == dto.Code ||
                    entity.ClientId == dto.ClientId,
                cancellationToken: cancellationToken);

            if (exists)
            {
                throw new InvalidOperationException(
                    "Application Code və ya Client ID artıq mövcuddur.");
            }

            var existingClient =
                await keycloakService.GetClientByClientIdAsync(
                dto.ClientId,
                cancellationToken);

            if (existingClient is not null)
            {
                throw new InvalidOperationException(
                    "Bu Client ID Keycloak-da artıq mövcuddur.");
            }

            Application application = new()
            {
                Uid = Guid.NewGuid(),

                Name = dto.Name.Trim(),
                Code = dto.Code,
                ClientId = dto.ClientId,
                Description = dto.Description,

                IconUrl = dto.IconUrl,
                LogoUrl = dto.LogoUrl,
                DisplayOrder = dto.DisplayOrder,

                IsEnabled = dto.IsEnabled,
                IsVisible = dto.IsVisible,

                IsUnderMaintenance =
                    dto.IsUnderMaintenance,

                Protocol = "openid-connect",

                IsPublicClient = true,
                StandardFlowEnabled = true,
                DirectAccessGrantsEnabled = false,
                ImplicitFlowEnabled = false,
                ServiceAccountsEnabled = false,
                AuthorizationServicesEnabled = false,

                SynchronizationStatus =
                    SynchronizationStatus.Pending,

                Version = 1,
                SynchronizedVersion = 0,

                CreatedBy = currentUserService.Uid,
                CreatedAt = DateTimeOffset.UtcNow,

                IsDeleted = false
            };

            ConfigureUrls(application, dto.BaseUrl);

            await writeRepository.AddAsync(
                entity: application,
                cancellationToken: cancellationToken);

            await outboxMessageService.EnqueueAsync(
                application: application,
                operation: ApplicationOperation.Create,
                cancellationToken: cancellationToken);

            await unitOfWork.SaveChangesAsync(
                cancellationToken);

            return application.ToGetDTO();
        }

        public async Task<ApplicationGetDTO> UpdateAsync(
            Guid uid,
            ApplicationUpdateDTO dto,
            CancellationToken cancellationToken)
        {
            Application application =
                await readRepository.GetByConditionAsync(
                    predicate: entity =>
                        entity.Uid == uid &&
                        !entity.IsDeleted,
                    isTracking: true,
                    cancellationToken: cancellationToken)
                ?? throw new KeyNotFoundException(
                    "Tətbiq tapılmadı.");

            if (SharedModule(application.ClientId) || application.SynchronizationStatus is
    SynchronizationStatus.Imported or
    SynchronizationStatus.AdoptionPending)
            {
                throw new InvalidOperationException(
                    "Əvvəlcə import edilmiş tətbiqin " +
                    "idarəetmə əlaqəsi tamamlanmalıdır.");
            }

            if (application.Version != dto.Version)
            {
                throw new DbUpdateConcurrencyException(
                    "Tətbiqin məlumatları dəyişdirilib.");
            }

            application.Name = dto.Name.Trim();
            application.Description = dto.Description;

            application.IconUrl = dto.IconUrl;
            application.LogoUrl = dto.LogoUrl;
            application.DisplayOrder = dto.DisplayOrder;

            application.IsEnabled = dto.IsEnabled;
            application.IsVisible = dto.IsVisible;

            application.IsUnderMaintenance =
                dto.IsUnderMaintenance;

            ConfigureUrls(application, dto.BaseUrl);

            application.LastModifiedBy =
                currentUserService.Uid;

            application.LastModifiedAt =
                DateTimeOffset.UtcNow;

            application.Version++;

            application.SynchronizationStatus =
                SynchronizationStatus.Pending;

            application.SynchronizationError = null;

            await outboxMessageService.EnqueueAsync(
                application: application,
                operation: ApplicationOperation.Update,
                cancellationToken: cancellationToken);

            await unitOfWork.SaveChangesAsync(
                cancellationToken);

            return application.ToGetDTO();
        }

        public async Task DeleteAsync(
            Guid uid,
            CancellationToken cancellationToken)
        {
            Application application =
                await readRepository.GetByConditionAsync(
                    predicate: entity =>
                        entity.Uid == uid &&
                        !entity.IsDeleted,
                    isTracking: true,
                    cancellationToken: cancellationToken)
                ?? throw new KeyNotFoundException(
                    "Tətbiq tapılmadı.");

            if (SharedModule(application.ClientId) || application.SynchronizationStatus is
    SynchronizationStatus.Imported or
    SynchronizationStatus.AdoptionPending)
            {
                throw new InvalidOperationException(
                    "Əvvəlcə import edilmiş tətbiqin " +
                    "idarəetmə əlaqəsi tamamlanmalıdır.");
            }

            application.IsDeleted = true;
            application.IsEnabled = false;
            application.IsVisible = false;

            application.DeletedBy = currentUserService.Uid;
            application.DeletedAt = DateTimeOffset.UtcNow;

            application.Version++;

            application.SynchronizationStatus =
                SynchronizationStatus.Pending;

            application.SynchronizationError = null;

            await outboxMessageService.EnqueueAsync(
                application: application,
                operation: ApplicationOperation.Delete,
                cancellationToken: cancellationToken);

            await unitOfWork.SaveChangesAsync(
                cancellationToken);
        }

        public async Task<ApplicationGetDTO?> GetByUidAsync(
            Guid uid,
            CancellationToken cancellationToken)
        {
            var application =
                await readRepository.GetByConditionAsync(
                    predicate: entity =>
                        entity.Uid == uid &&
                        !entity.IsDeleted,
                    isTracking: false,
                    cancellationToken: cancellationToken);

            return application?.ToGetDTO();
        }

        public async Task<List<ApplicationGetDTO>> GetAllAsync(
            CancellationToken cancellationToken)
        {
            var applications =
                await readRepository.GetWhereAsQueryable(
                    predicate: entity => !entity.IsDeleted,
                    isTracking: false)
                .OrderBy(entity => entity.DisplayOrder)
                .ToListAsync(cancellationToken);

            return applications
                .Select(entity => entity.ToGetDTO())
                .ToList();
        }

        public async Task<List<ApplicationOptionDTO>> GetOptionsAsync(
             CancellationToken cancellationToken)
        {
            return await readRepository
                .GetWhereAsQueryable(
                    predicate: entity => !entity.IsDeleted &&
                        entity.ClientId != "parcel-neighbors" && entity.ClientId != "digital-archive",
                    isTracking: false)
                .OrderBy(entity => entity.DisplayOrder)
                .ThenBy(entity => entity.Name)
                .ThenBy(entity => entity.Uid)
                .Select(entity => new ApplicationOptionDTO
                {
                    Value = entity.Uid,
                    Label = entity.Name
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<List<ApplicationGetDTO>>
            GetMyApplicationsAsync(
                CancellationToken cancellationToken)
        {
            var currentUser =
                currentUserService.GetCurrentUser();

            HashSet<string> permissions = new(
                currentUser.Permissions,
                StringComparer.Ordinal);

            var applications =
                await readRepository.GetWhereAsQueryable(
                    predicate: entity =>
                        !entity.IsDeleted &&
                        entity.IsEnabled &&
                        entity.IsVisible &&
                        !entity.IsUnderMaintenance &&
                        ((entity.SynchronizationStatus == SynchronizationStatus.Synchronized && entity.Version == entity.SynchronizedVersion) ||
                         (entity.SynchronizationStatus == SynchronizationStatus.Imported &&
                          (entity.ClientId == "parcel-neighbors" || entity.ClientId == "digital-archive"))),
                    isTracking: false)
                .OrderBy(entity => entity.DisplayOrder)
                .ToListAsync(cancellationToken);

            return applications
                .Where(entity =>
                    permissions.Contains(
                        $"{entity.Code}.access"))
                .Select(entity => entity.ToGetDTO())
                .ToList();
        }

        private void ConfigureUrls(
            Application application,
            string url)
        {
            if (!Uri.TryCreate(
                    url,
                    UriKind.Absolute,
                    out Uri? uri) ||
                !string.IsNullOrEmpty(uri.UserInfo) ||
                !string.IsNullOrEmpty(uri.Query) ||
                !string.IsNullOrEmpty(uri.Fragment))
            {
                throw new ArgumentException(
                    "Tətbiqin URL ünvanı düzgün deyil.");
            }

            bool allowed =
                uri.Scheme == Uri.UriSchemeHttps ||
                (
                    environment.IsDevelopment() &&
                    uri.Scheme == Uri.UriSchemeHttp &&
                    uri.IsLoopback
                );

            if (!allowed)
            {
                throw new ArgumentException(
                    "HTTPS protokolundan istifadə edilməlidir.");
            }

            string baseUrl =
                uri.AbsoluteUri.TrimEnd('/');

            application.RootUrl = baseUrl;
            application.BaseUrl = baseUrl;

            application.RedirectUris =
            [
                $"{baseUrl}/auth/callback"
            ];

            application.WebOrigins =
            [
                uri.GetLeftPart(UriPartial.Authority)
            ];

            var attributes = JsonSerializer
                .Deserialize<Dictionary<string, string>>(
                    application.Attributes) ?? [];

            attributes["pkce.code.challenge.method"] =
                "S256";

            attributes["post.logout.redirect.uris"] =
                $"{baseUrl}/login";

            application.Attributes =
                JsonSerializer.Serialize(attributes);
        }

        public async Task<ApplicationGetDTO> ImportAsync(
    string clientId,
    CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(clientId) ||
                clientId.Length > 100 ||
                !System.Text.RegularExpressions.Regex.IsMatch(
                    clientId,
                    @"^[a-z0-9]+(?:-[a-z0-9]+)*$"))
            {
                throw new ArgumentException(
                    "Client ID düzgün formatda deyil.");
            }

            string[] protectedClients =
            [
                "account",
        "account-console",
        "admin-cli",
        "broker",
        "realm-management",
        "security-admin-console",
        "dedkr-portal",
        "dedkr-identity-api",
        "dedkr-identity-admin",
        "dedkr-apps"
            ];

            if (ProtectedClients.IsProtected(clientId) || protectedClients.Contains(
                clientId,
                StringComparer.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    "Sistem Client-i import edilə bilməz.");
            }

            var existingClient =
                await keycloakService.GetClientByClientIdAsync(
                    clientId,
                    cancellationToken)
                ?? throw new KeyNotFoundException(
                    "Keycloak Client tapılmadı.");

            var client =
                await keycloakService.GetClientByIdAsync(
                    existingClient.Id,
                    cancellationToken)
                ?? throw new KeyNotFoundException(
                    "Keycloak Client tapılmadı.");

            bool externalModule = SharedModule(clientId);
            var launchUrl = externalModule ? configuration[$"ExternalModules:{clientId}:BaseUrl"] : client.BaseUrl;
            if (client.Protocol != "openid-connect" || !client.Enabled)
                throw new InvalidOperationException("Aktiv OIDC Client tələb olunur.");
            if (!externalModule && (!client.PublicClient || !client.StandardFlowEnabled ||
                client.DirectAccessGrantsEnabled || client.ImplicitFlowEnabled || client.ServiceAccountsEnabled ||
                client.Attributes is null || !client.Attributes.TryGetValue("pkce.code.challenge.method", out var pkce) || pkce != "S256"))
                throw new InvalidOperationException("Client tətbiq standartlarına uyğun deyil.");
            if (!Uri.TryCreate(launchUrl, UriKind.Absolute, out var importedUrl) ||
                !string.IsNullOrEmpty(importedUrl.UserInfo) || !string.IsNullOrEmpty(importedUrl.Query) ||
                !string.IsNullOrEmpty(importedUrl.Fragment) ||
                !(importedUrl.Scheme == Uri.UriSchemeHttps || (environment.IsDevelopment() && importedUrl.IsLoopback && importedUrl.Scheme == Uri.UriSchemeHttp)))
                throw new ArgumentException("Təhlükəsiz Base URL tələb olunur.");
            if (client.Attributes?.ContainsKey("dedkr.application.id") == true)
                throw new InvalidOperationException("Client artıq idarəetmə sisteminə bağlıdır.");

            bool exists = await readRepository.ExistAsync(
                predicate: entity =>
                    entity.Code == clientId ||
                    entity.ClientId == clientId ||
                    entity.KeycloakClientId == client.Id,
                cancellationToken: cancellationToken);

            if (exists)
            {
                throw new InvalidOperationException(
                    "Tətbiq artıq kataloqda mövcuddur.");
            }

            Application application = new()
            {
                Uid = Guid.NewGuid(),

                KeycloakClientId = client.Id,

                Name = externalModule ? (clientId == "parcel-neighbors" ? "Qonşu sərhədlər" : "Rəqəmsal arxiv") :
                    (string.IsNullOrWhiteSpace(client.Name) ? client.ClientId : client.Name),

                Code = client.ClientId,

                ClientId = client.ClientId,

                Description = client.Description,

                Protocol = client.Protocol,

                RootUrl = client.RootUrl,

                BaseUrl = launchUrl!,

                AdminUrl = client.AdminUrl,

                RedirectUris = client.RedirectUris ?? [],

                WebOrigins = client.WebOrigins ?? [],

                IsEnabled = client.Enabled,

                IsPublicClient = client.PublicClient,

                StandardFlowEnabled =
                    client.StandardFlowEnabled,

                DirectAccessGrantsEnabled =
                    client.DirectAccessGrantsEnabled,

                ImplicitFlowEnabled =
                    client.ImplicitFlowEnabled,

                ServiceAccountsEnabled =
                    client.ServiceAccountsEnabled,

                AuthorizationServicesEnabled =
                    client.AuthorizationServicesEnabled,

                Attributes = externalModule ? "{}" : JsonSerializer.Serialize(
                    new Dictionary<string, string>
                    {
                        ["pkce.code.challenge.method"] = "S256"
                    }),

                DisplayOrder = 0,

                IsVisible = externalModule,

                IsUnderMaintenance = false,

                SynchronizationStatus =
                    SynchronizationStatus.Imported,

                Version = 1,

                SynchronizedVersion = 0,

                CreatedBy = currentUserService.Uid,

                CreatedAt = DateTimeOffset.UtcNow,

                IsDeleted = false
            };

            await writeRepository.AddAsync(
                entity: application,
                cancellationToken: cancellationToken);

            await unitOfWork.SaveChangesAsync(
                cancellationToken);

            return application.ToGetDTO();
        }

        public async Task<ApplicationGetDTO> AdoptAsync(
    Guid uid,
    CancellationToken cancellationToken)
        {
            Application application =
                await readRepository.GetByConditionAsync(
                    predicate: entity =>
                        entity.Uid == uid &&
                        !entity.IsDeleted,
                    isTracking: true,
                    cancellationToken: cancellationToken)
                ?? throw new KeyNotFoundException(
                    "Tətbiq tapılmadı.");

            if (SharedModule(application.ClientId))
                throw new InvalidOperationException("Ortaq host modulları yalnız kataloqda qeydiyyata alınır; Adopt edilmir.");

            if (application.SynchronizationStatus !=
                SynchronizationStatus.Imported)
            {
                throw new InvalidOperationException(
                    "Yalnız import edilmiş tətbiqlər " +
                    "idarəetməyə bağlana bilər.");
            }

            if (!application.KeycloakClientId.HasValue)
            {
                throw new InvalidOperationException(
                    "Keycloak Client UUID mövcud deyil.");
            }

            application.SynchronizationStatus =
                SynchronizationStatus.AdoptionPending;

            application.SynchronizationError = null;

            application.LastModifiedBy =
                currentUserService.Uid;

            application.LastModifiedAt =
                DateTimeOffset.UtcNow;

            application.Version++;

            await outboxMessageService.EnqueueAsync(
                application: application,
                operation: ApplicationOperation.Adopt,
                cancellationToken: cancellationToken);

            await unitOfWork.SaveChangesAsync(
                cancellationToken);

            return application.ToGetDTO();
        }

    }
}
