using DEDKR.Identity.WebAPI.DTOs.Application;
using DEDKR.Identity.WebAPI.DTOs.Keycloak;
using DEDKR.Identity.WebAPI.Entities;
using System.Text.Json;

namespace DEDKR.Identity.WebAPI.Mappings
{
    public static class ApplicationMapping
    {
        public static ApplicationGetDTO ToGetDTO(
            this Application entity)
        {
            return new ApplicationGetDTO
            {
                Uid = entity.Uid,
                KeycloakClientId = entity.KeycloakClientId,

                Name = entity.Name,
                Code = entity.Code,
                ClientId = entity.ClientId,
                Description = entity.Description,

                BaseUrl = entity.BaseUrl,
                IconUrl = entity.IconUrl,
                LogoUrl = entity.LogoUrl,

                DisplayOrder = entity.DisplayOrder,
                IsEnabled = entity.IsEnabled,
                IsVisible = entity.IsVisible,

                IsUnderMaintenance =
                    entity.IsUnderMaintenance,

                SynchronizationStatus =
                    entity.SynchronizationStatus,

                LastSynchronizedAt =
                    entity.LastSynchronizedAt,

                SynchronizationError = entity.SynchronizationError,

                Version = entity.Version,

                SynchronizedVersion =
                    entity.SynchronizedVersion
            };
        }

        public static KeycloakClientStoreDTO ToClientDTO(
            this Application entity)
        {
            var attributes = JsonSerializer
                .Deserialize<Dictionary<string, string>>(
                    entity.Attributes) ?? [];

            attributes["dedkr.application.id"] =
                entity.Uid.ToString();

            return new KeycloakClientStoreDTO
            {
                ClientId = entity.ClientId,
                Name = entity.Name,
                Description = entity.Description,
                Protocol = entity.Protocol,

                Enabled = entity.IsEnabled &&
                    !entity.IsDeleted,

                PublicClient = entity.IsPublicClient,

                StandardFlowEnabled =
                    entity.StandardFlowEnabled,

                DirectAccessGrantsEnabled =
                    entity.DirectAccessGrantsEnabled,

                ImplicitFlowEnabled =
                    entity.ImplicitFlowEnabled,

                ServiceAccountsEnabled =
                    entity.ServiceAccountsEnabled,

                AuthorizationServicesEnabled =
                    entity.AuthorizationServicesEnabled,

                RootUrl = entity.RootUrl,
                BaseUrl = entity.BaseUrl,
                AdminUrl = entity.AdminUrl,

                RedirectUris = entity.RedirectUris,
                WebOrigins = entity.WebOrigins,

                Attributes = attributes
            };
        }
    }
}
