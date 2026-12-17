namespace DEDKR.Identity.WebAPI.DTOs.Keycloak
{
    public class KeycloakClientStoreDTO
    {
        // General settings

        public string ClientId { get; set; } = null!;

        public string Name { get; set; } = null!;

        public string? Description { get; set; }

        public string Protocol { get; set; } = "openid-connect";

        public bool Enabled { get; set; } = true;

        // Capability configuration

        public bool FullScopeAllowed { get; set; } = false;

        public bool PublicClient { get; set; } = true;

        public bool StandardFlowEnabled { get; set; } = true;

        public bool DirectAccessGrantsEnabled { get; set; }

        public bool ImplicitFlowEnabled { get; set; }

        public bool ServiceAccountsEnabled { get; set; }

        public bool AuthorizationServicesEnabled { get; set; }

        // Login settings

        public string? RootUrl { get; set; }

        public string? BaseUrl { get; set; }

        public string? AdminUrl { get; set; }

        public string[] RedirectUris { get; set; } = [];

        public string[] WebOrigins { get; set; } = [];

        // Additional configuration

        public Dictionary<string, string> Attributes { get; set; } = [];
    }
}
