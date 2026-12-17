namespace DEDKR.Identity.WebAPI.DTOs.Keycloak
{
    public class KeycloakClientGetDTO
    {
        public Guid Id { get; set; }

        public string ClientId { get; set; } = null!;

        public string? Name { get; set; }

        public string? Description { get; set; }

        public string? Protocol { get; set; }

        public bool Enabled { get; set; }

        public bool PublicClient { get; set; }

        public bool StandardFlowEnabled { get; set; }

        public bool DirectAccessGrantsEnabled { get; set; }

        public bool ImplicitFlowEnabled { get; set; }

        public bool ServiceAccountsEnabled { get; set; }

        public bool AuthorizationServicesEnabled { get; set; }

        public string? RootUrl { get; set; }

        public string? BaseUrl { get; set; }

        public string? AdminUrl { get; set; }

        public string[] RedirectUris { get; set; } = [];

        public string[] WebOrigins { get; set; } = [];

        public Dictionary<string, string> Attributes { get; set; } = [];
    }
}
