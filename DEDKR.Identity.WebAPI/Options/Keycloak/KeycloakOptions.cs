namespace DEDKR.Identity.WebAPI.Options.Keycloak
{
    public class KeycloakOptions
    {
        public string HostName { get; set; } = null!;

        public string RealmName { get; set; } = null!;

        public string ClientId { get; set; } = null!;

        public string ClientSecret { get; set; } = null!;

        public string Audience { get; set; } = null!;

        public string[] AllowedAuthorizedParties { get; set; } = ["dedkr-portal"];

        public string Authority =>
            $"{HostName.TrimEnd('/')}/realms/{RealmName}";

        public string TokenEndpoint =>
            $"{Authority}/protocol/openid-connect/token";

        public string LogoutEndpoint =>
            $"{Authority}/protocol/openid-connect/logout";

        public string UserInfoEndpoint =>
            $"{Authority}/protocol/openid-connect/userinfo";

        public string IntrospectionEndpoint =>
            $"{Authority}/protocol/openid-connect/token/introspect";

        public string AdminEndpoint =>
            $"{HostName.TrimEnd('/')}/admin/realms/{RealmName}";

        public string ClientsEndpoint =>
            $"{AdminEndpoint}/clients";
    }
}
