using DEDKR.Identity.WebAPI.DTOs.Keycloak;

namespace DEDKR.Identity.WebAPI.Services.Abstracts
{
    public interface IKeycloakService
    {
        Task<System.Text.Json.JsonElement?> SendAdminAsync(HttpMethod method, string relativePath, object? body, CancellationToken cancellationToken);
        Task<string> GetAccessTokenAsync(
            CancellationToken cancellationToken = default);

        Task<KeycloakClientGetDTO?> GetClientByClientIdAsync(
            string clientId,
            CancellationToken cancellationToken = default);

        Task<KeycloakClientGetDTO?> GetClientByIdAsync(
            Guid clientUuid,
            CancellationToken cancellationToken = default);

        Task<Guid> CreateClientAsync(
            KeycloakClientStoreDTO dto,
            CancellationToken cancellationToken = default);

        Task UpdateClientAsync(
            Guid clientUuid,
            KeycloakClientStoreDTO dto,
            CancellationToken cancellationToken = default);

        Task DeleteClientAsync(
            Guid clientUuid,
            CancellationToken cancellationToken = default);

        Task<KeycloakClientGetDTO> AdoptClientAsync(
            Guid clientUuid,
            string clientId,
            Guid applicationUid,
            CancellationToken cancellationToken = default);
    }
}
