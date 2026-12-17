using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;
using System.Text.Json;

namespace DEDKR.Identity.WebAPI.Common.Security;

/// <summary>Strict discovery and JWKS retrieval for the configured development realm.</summary>
public sealed class KeycloakConfigurationRetriever(string authority)
    : IConfigurationRetriever<OpenIdConnectConfiguration>
{
    public async Task<OpenIdConnectConfiguration> GetConfigurationAsync(
        string address, IDocumentRetriever retriever, CancellationToken cancel)
    {
        // Read the required OIDC fields explicitly so optional metadata fields
        // cannot silently prevent the signing-key URI from being populated.
        using var metadata = JsonDocument.Parse(
            await retriever.GetDocumentAsync(address, cancel));
        var root = metadata.RootElement;
        var issuer = root.GetProperty("issuer").GetString();
        var jwksUri = root.GetProperty("jwks_uri").GetString();
        var expectedJwksUri = $"{authority}/protocol/openid-connect/certs";

        if (!string.Equals(issuer, authority, StringComparison.Ordinal) ||
            !string.Equals(jwksUri, expectedJwksUri, StringComparison.Ordinal))
            throw new InvalidOperationException("Keycloak discovery issuer or JWKS URI does not match the configured realm.");

        var keySet = new JsonWebKeySet(
            await retriever.GetDocumentAsync(expectedJwksUri, cancel));
        var configuration = new OpenIdConnectConfiguration
        {
            Issuer = authority,
            JwksUri = expectedJwksUri,
            JsonWebKeySet = keySet
        };
        foreach (var key in keySet.GetSigningKeys())
            configuration.SigningKeys.Add(key);

        if (configuration.SigningKeys.Count == 0)
            throw new InvalidOperationException("Keycloak JWKS returned no usable signing keys.");

        return configuration;
    }
}
