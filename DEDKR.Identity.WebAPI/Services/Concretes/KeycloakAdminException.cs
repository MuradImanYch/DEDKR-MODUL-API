using System.Net;

namespace DEDKR.Identity.WebAPI.Services.Concretes;

public sealed class KeycloakAdminException(HttpStatusCode upstreamStatus) : Exception("Keycloak Admin API əməliyyatı uğursuz oldu.")
{
    public int StatusCode => UpstreamStatus switch
    {
        HttpStatusCode.NotFound => 404,
        HttpStatusCode.Conflict => 409,
        HttpStatusCode.BadRequest => 400,
        _ => 502
    };
    public HttpStatusCode UpstreamStatus { get; } = upstreamStatus;
}

public sealed class ManagementForbiddenException() : Exception("Bu əməliyyata icazə verilmir.") { }
