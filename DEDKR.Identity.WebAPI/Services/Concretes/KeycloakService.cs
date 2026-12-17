using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;
using DEDKR.Identity.WebAPI.DTOs.Keycloak;
using DEDKR.Identity.WebAPI.Options.Keycloak;
using DEDKR.Identity.WebAPI.Services.Abstracts;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;

namespace DEDKR.Identity.WebAPI.Services.Concretes
{
    public sealed class KeycloakService(
        HttpClient httpClient,
        IOptions<KeycloakOptions> options, IMemoryCache cache) : IKeycloakService
    {
        private readonly KeycloakOptions _options = options.Value;
        private static readonly SemaphoreSlim TokenLock = new(1, 1);
        private string CacheKey => $"keycloak-admin:{_options.Authority}:{_options.ClientId}";

        public async Task<JsonElement?> SendAdminAsync(HttpMethod method, string relativePath, object? body, CancellationToken cancellationToken)
        {
            using var request = await CreateRequestAsync(method, $"{_options.AdminEndpoint}/{relativePath}", cancellationToken);
            if (body is not null) request.Content = JsonContent.Create(body);
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.Unauthorized) cache.Remove(CacheKey);
            if (!response.IsSuccessStatusCode)
                throw new KeycloakAdminException(response.StatusCode);
            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            if (string.IsNullOrWhiteSpace(json)) return null;
            using var doc = JsonDocument.Parse(json);
            return doc.RootElement.Clone();
        }


        public async Task<string> GetAccessTokenAsync(
            CancellationToken cancellationToken = default)
        {
            if (cache.TryGetValue<string>(CacheKey, out var cached) && cached is not null) return cached;
            await TokenLock.WaitAsync(cancellationToken);
            try
            {
            if (cache.TryGetValue<string>(CacheKey, out cached) && cached is not null) return cached;
            using var content = new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["client_id"] = _options.ClientId,
                    ["client_secret"] = _options.ClientSecret
                });

            using var response = await httpClient.PostAsync(
                _options.TokenEndpoint,
                content,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.Unauthorized) cache.Remove(CacheKey);
            response.EnsureSuccessStatusCode();

            var token = await response.Content
                .ReadFromJsonAsync<KeycloakTokenDTO>(
                    cancellationToken: cancellationToken);

            if (string.IsNullOrWhiteSpace(token?.AccessToken))
                throw new HttpRequestException("Keycloak access token could not be obtained.");
            if (token.ExpiresIn > 30)
                cache.Set(CacheKey, token.AccessToken, TimeSpan.FromSeconds(token.ExpiresIn - 30));
            return token.AccessToken;
            }
            finally { TokenLock.Release(); }
        }

        public async Task<KeycloakClientGetDTO?> GetClientByClientIdAsync(
            string clientId,
            CancellationToken cancellationToken = default)
        {
            string endpoint =
                $"{_options.ClientsEndpoint}" +
                $"?clientId={Uri.EscapeDataString(clientId)}";

            using var request = await CreateRequestAsync(
                HttpMethod.Get,
                endpoint,
                cancellationToken);

            using var response = await httpClient.SendAsync(
                request,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.Unauthorized) cache.Remove(CacheKey);
            response.EnsureSuccessStatusCode();

            var clients = await response.Content
                .ReadFromJsonAsync<List<KeycloakClientGetDTO>>(
                    cancellationToken: cancellationToken);

            return clients?.SingleOrDefault(
                x => x.ClientId == clientId);
        }

        public async Task<KeycloakClientGetDTO?> GetClientByIdAsync(
            Guid clientUuid,
            CancellationToken cancellationToken = default)
        {
            using var request = await CreateRequestAsync(
                HttpMethod.Get,
                $"{_options.ClientsEndpoint}/{clientUuid}",
                cancellationToken);

            using var response = await httpClient.SendAsync(
                request,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;

            if (response.StatusCode == HttpStatusCode.Unauthorized) cache.Remove(CacheKey);
            response.EnsureSuccessStatusCode();

            return await response.Content
                .ReadFromJsonAsync<KeycloakClientGetDTO>(
                    cancellationToken: cancellationToken);
        }

        public async Task<Guid> CreateClientAsync(
            KeycloakClientStoreDTO dto,
            CancellationToken cancellationToken = default)
        {
            using var request = await CreateRequestAsync(
                HttpMethod.Post,
                _options.ClientsEndpoint,
                cancellationToken);

            request.Content = JsonContent.Create(dto);

            using var response = await httpClient.SendAsync(
                request,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.Unauthorized) cache.Remove(CacheKey);
            response.EnsureSuccessStatusCode();

            string? id = response.Headers.Location?
                .ToString()
                .TrimEnd('/')
                .Split('/')
                .LastOrDefault();

            if (Guid.TryParse(id, out Guid clientUuid))
                return clientUuid;

            var client = await GetClientByClientIdAsync(
                dto.ClientId,
                cancellationToken);

            return client?.Id
                ?? throw new InvalidOperationException(
                    "Keycloak client UUID could not be obtained.");
        }


        public async Task UpdateClientAsync(
            Guid clientUuid,
            KeycloakClientStoreDTO dto,
            CancellationToken cancellationToken = default)
        {
            string endpoint =
                $"{_options.ClientsEndpoint}/{clientUuid}";

            using var getRequest = await CreateRequestAsync(
                HttpMethod.Get,
                endpoint,
                cancellationToken);

            using var getResponse = await httpClient.SendAsync(
                getRequest,
                cancellationToken);

            getResponse.EnsureSuccessStatusCode();

            string json = await getResponse.Content
                .ReadAsStringAsync(cancellationToken);

            var existing = JsonNode.Parse(json)?.AsObject()
                ?? throw new InvalidOperationException(
                    "Invalid client representation.");

            var desired = System.Text.Json.JsonSerializer
                .SerializeToNode(
                    dto,
                    new System.Text.Json.JsonSerializerOptions(
                        System.Text.Json.JsonSerializerDefaults.Web))
                ?.AsObject()
                ?? throw new InvalidOperationException(
                    "Invalid client configuration.");

            foreach (var property in desired)
            {
                if (property.Key == "attributes")
                    continue;

                existing[property.Key] =
                    property.Value?.DeepClone();
            }

            var attributes = existing["attributes"] as JsonObject
                ?? new JsonObject();

            foreach (var attribute in dto.Attributes)
            {
                attributes[attribute.Key] = attribute.Value;
            }

            if (existing["attributes"] is not JsonObject)
                existing["attributes"] = attributes;

            existing.Remove("secret");
            existing.Remove("registrationAccessToken");
            existing.Remove("access");
            existing.Remove("protocolMappers");
            existing.Remove("defaultClientScopes");
            existing.Remove("optionalClientScopes");

            using var request = await CreateRequestAsync(
                HttpMethod.Put,
                endpoint,
                cancellationToken);

            request.Content = JsonContent.Create(existing);

            using var response = await httpClient.SendAsync(
                request,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.Unauthorized) cache.Remove(CacheKey);
            response.EnsureSuccessStatusCode();
        }


        public async Task DeleteClientAsync(
            Guid clientUuid,
            CancellationToken cancellationToken = default)
        {
            using var request = await CreateRequestAsync(
                HttpMethod.Delete,
                $"{_options.ClientsEndpoint}/{clientUuid}",
                cancellationToken);

            using var response = await httpClient.SendAsync(
                request,
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return;

            if (response.StatusCode == HttpStatusCode.Unauthorized) cache.Remove(CacheKey);
            response.EnsureSuccessStatusCode();
        }


        private async Task<HttpRequestMessage> CreateRequestAsync(
            HttpMethod method,
            string endpoint,
            CancellationToken cancellationToken)
        {
            string token = await GetAccessTokenAsync(
                cancellationToken);

            var request = new HttpRequestMessage(
                method,
                endpoint);

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    token);

            return request;
        }

        public async Task<KeycloakClientGetDTO> AdoptClientAsync(
    Guid clientUuid,
    string clientId,
    Guid applicationUid,
    CancellationToken cancellationToken = default)
        {
            string endpoint =
                $"{_options.ClientsEndpoint}/{clientUuid}";

            using var getRequest = await CreateRequestAsync(
                HttpMethod.Get,
                endpoint,
                cancellationToken);

            using var getResponse = await httpClient.SendAsync(
                getRequest,
                cancellationToken);

            if (getResponse.StatusCode == HttpStatusCode.NotFound)
            {
                throw new KeyNotFoundException(
                    "Keycloak Client tapılmadı.");
            }

            getResponse.EnsureSuccessStatusCode();

            string json = await getResponse.Content
                .ReadAsStringAsync(cancellationToken);

            var existing = JsonNode.Parse(json)?.AsObject()
                ?? throw new InvalidOperationException(
                    "Invalid client representation.");

            if (existing["clientId"]?.GetValue<string>() != clientId)
            {
                throw new InvalidOperationException(
                    "Keycloak Client ID mismatch.");
            }

            var attributes = existing["attributes"] as JsonObject
                ?? new JsonObject();

            if (existing["publicClient"]?.GetValue<bool>() != true ||
                existing["standardFlowEnabled"]?.GetValue<bool>() != true ||
                existing["directAccessGrantsEnabled"]?.GetValue<bool>() == true ||
                existing["implicitFlowEnabled"]?.GetValue<bool>() == true ||
                existing["serviceAccountsEnabled"]?.GetValue<bool>() == true ||
                existing["protocol"]?.GetValue<string>() != "openid-connect" ||
                attributes["pkce.code.challenge.method"]?.GetValue<string>() != "S256")
            {
                throw new InvalidOperationException(
                    "Client tətbiq standartlarına uyğun deyil.");
            }

            const string ownershipKey = "dedkr.application.id";

            if (attributes.ContainsKey(ownershipKey))
            {
                if (!Guid.TryParse(
                        attributes[ownershipKey]?.ToString(),
                        out Guid ownerUid) ||
                    ownerUid != applicationUid)
                {
                    throw new InvalidOperationException(
                        "Keycloak client ownership mismatch.");
                }
            }
            else
            {
                attributes[ownershipKey] =
                    applicationUid.ToString();

                if (existing["attributes"] is not JsonObject)
                {
                    existing["attributes"] = attributes;
                }

                existing.Remove("secret");
                existing.Remove("registrationAccessToken");
                existing.Remove("access");
                existing.Remove("protocolMappers");
                existing.Remove("defaultClientScopes");
                existing.Remove("optionalClientScopes");

                using var updateRequest =
                    await CreateRequestAsync(
                        HttpMethod.Put,
                        endpoint,
                        cancellationToken);

                updateRequest.Content =
                    JsonContent.Create(existing);

                using var updateResponse =
                    await httpClient.SendAsync(
                        updateRequest,
                        cancellationToken);

                updateResponse.EnsureSuccessStatusCode();
            }

            var client = await GetClientByIdAsync(
                clientUuid,
                cancellationToken)
                ?? throw new KeyNotFoundException(
                    "Keycloak Client tapılmadı.");

            if (client.ClientId != clientId ||
                client.Attributes is null ||
                !client.Attributes.TryGetValue(
                    ownershipKey,
                    out string? owner) ||
                !Guid.TryParse(owner, out Guid verifiedUid) ||
                verifiedUid != applicationUid)
            {
                throw new InvalidOperationException(
                    "Client ownership verification failed.");
            }

            return client;
        }

    }
}
