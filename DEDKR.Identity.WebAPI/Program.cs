using DEDKR.Identity.WebAPI.Common.Security;
using DEDKR.Identity.WebAPI.Services.Concretes;
using DEDKR.Identity.WebAPI.Data.Contexts;
using DEDKR.Identity.WebAPI.Extensions;
using DEDKR.Identity.WebAPI.Options.Keycloak;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Microsoft.Data.SqlClient;

namespace DEDKR.Identity.WebAPI
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            builder.Services.AddControllers();

            builder.Services.AddEndpointsApiExplorer();

            builder.Services.AddSwaggerGen(options =>
            {
                options.AddSecurityDefinition(
                    "Bearer",
                    new OpenApiSecurityScheme
                    {
                        Name = "Authorization",
                        Type = SecuritySchemeType.Http,
                        Scheme = "bearer",
                        BearerFormat = "JWT",
                        In = ParameterLocation.Header
                    });

                options.AddSecurityRequirement(
                    new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type =
                                        ReferenceType.SecurityScheme,

                                    Id = "Bearer"
                                }
                            },
                            Array.Empty<string>()
                        }
                    });
            });

            builder.Services.AddDbContext<IdentityDbContext>(
                options =>
                {
                    string connectionString =
                        builder.Configuration
                            .GetConnectionString("IdentityDb")
                        ?? throw new InvalidOperationException(
                            "Database connection string is missing.");

                    options.UseSqlServer(connectionString);
                });

            builder.Services.AddOptions<KeycloakOptions>()
                .Bind(
                    builder.Configuration.GetSection("Keycloak"))
                .Validate(options =>
                    Uri.TryCreate(
                        options.HostName,
                        UriKind.Absolute,
                        out _) &&
                    !string.IsNullOrWhiteSpace(
                        options.RealmName) &&
                    !string.IsNullOrWhiteSpace(
                        options.ClientId) &&
                    !string.IsNullOrWhiteSpace(
                        options.ClientSecret) &&
                    !string.IsNullOrWhiteSpace(
                        options.Audience) &&
                    options.AllowedAuthorizedParties is { Length: > 0 } &&
                    options.AllowedAuthorizedParties.All(p => !string.IsNullOrWhiteSpace(p)),
                    "Keycloak configuration is invalid.")
                .ValidateOnStart();

            KeycloakOptions keycloakOptions =
                builder.Configuration
                    .GetSection("Keycloak")
                    .Get<KeycloakOptions>()
                ?? throw new InvalidOperationException(
                    "Keycloak configuration is missing.");

            builder.Services
                .AddAuthentication(
                    JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority =
                        keycloakOptions.Authority;

                    options.Audience =
                        keycloakOptions.Audience;

                    options.RequireHttpsMetadata =
                        !builder.Environment.IsDevelopment();

                    options.MetadataAddress = $"{keycloakOptions.Authority}/.well-known/openid-configuration";
                    options.RefreshOnIssuerKeyNotFound = true;
                    options.BackchannelTimeout = TimeSpan.FromSeconds(15);

                    // Development only: connect directly to the configured internal realm.
                    // Discovery and JWKS are both fetched without the system proxy.
                    if (builder.Environment.IsDevelopment() &&
                        builder.Configuration.GetValue<bool>("Keycloak:DirectMetadataConnection"))
                    {
                        options.Backchannel = new HttpClient(new HttpClientHandler
                        {
                            UseProxy = false,
                            AllowAutoRedirect = false
                        }) { Timeout = options.BackchannelTimeout };

                        options.ConfigurationManager =
                            new Microsoft.IdentityModel.Protocols.ConfigurationManager<OpenIdConnectConfiguration>(
                                options.MetadataAddress,
                                new KeycloakConfigurationRetriever(keycloakOptions.Authority),
                                new HttpDocumentRetriever(options.Backchannel)
                                {
                                    RequireHttps = options.RequireHttpsMetadata
                                });
                    }

                    options.MapInboundClaims = false;
                    options.Events = new JwtBearerEvents
                    {
                        OnAuthenticationFailed = context =>
                        {
                            var logger = context.HttpContext.RequestServices
                                .GetRequiredService<ILogger<Program>>();
                            // Never log access tokens, secrets, or raw exception messages.
                            logger.LogWarning("JWT validation failed: {ExceptionType}; cause: {CauseType}; authority: {Authority}",
                                context.Exception.GetType().Name,
                                context.Exception.InnerException?.GetType().Name,
                                keycloakOptions.Authority);
                            return Task.CompletedTask;
                        },
                        OnTokenValidated = context =>
                        {
                            var party = context.Principal?.FindFirst("azp")?.Value;
                            if (party is null || !keycloakOptions.AllowedAuthorizedParties.Contains(party, StringComparer.Ordinal))
                                context.Fail("Untrusted authorized party.");
                            return Task.CompletedTask;
                        }
                    };

                    options.TokenValidationParameters
                        .ValidateIssuer = true;

                    options.TokenValidationParameters
                        .ValidIssuer = keycloakOptions.Authority;

                    options.TokenValidationParameters
                        .ValidateAudience = true;

                    options.TokenValidationParameters
                        .ValidateLifetime = true;

                    options.TokenValidationParameters
                        .ValidateIssuerSigningKey = true;

                    options.TokenValidationParameters
                        .ClockSkew = TimeSpan.FromSeconds(30);
                });


            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("ViewApplicationOptions", policy => policy.RequireAuthenticatedUser().RequireAssertion(c =>
                    IdentityClaims.Read(c.User, "permissions").Any(p => p is "applications.manage" or "roles.manage")));
                options.AddPolicy(
                    "ManageApplications",
                    policy =>
                    {
                        policy.RequireAuthenticatedUser();

                        policy.RequireAssertion(c => IdentityClaims.Read(c.User, "permissions").Contains("applications.manage"));
                    });

                options.AddPolicy(
                    "ManageUsers",
                    policy =>
                    {
                        policy.RequireAuthenticatedUser();

                        policy.RequireAssertion(c => IdentityClaims.Read(c.User, "permissions").Contains("users.manage"));
                    });

                options.AddPolicy(
                    "ManageRoles",
                    policy =>
                    {
                        policy.RequireAuthenticatedUser();

                        policy.RequireAssertion(c => IdentityClaims.Read(c.User, "permissions").Contains("roles.manage"));
                    });
            });


            builder.Services.AddRepositories();

            builder.Services.AddUnitOfWork();

            builder.Services.AddServices();

            builder.Services.AddWorkers();


            string[] allowedOrigins =
                builder.Configuration
                    .GetSection("AllowedOrigins")
                    .Get<string[]>() ?? [];

            builder.Services.AddCors(options =>
            {
                options.AddPolicy("IdentityApplications",
                    policy =>
                    {
                        policy.WithOrigins(allowedOrigins)
                            .AllowAnyHeader()
                            .AllowAnyMethod();
                    });
            });


            builder.Services.AddProblemDetails();

            var app = builder.Build();

            app.UseExceptionHandler(errorApp =>
            {
                errorApp.Run(async context =>
                {
                    var exception = context.Features
                        .Get<IExceptionHandlerFeature>()?.Error;

                    int statusCode = exception switch
                    {
                        UnauthorizedAccessException => 401,

                        ManagementForbiddenException => 403,

                        KeycloakAdminException e => e.StatusCode,

                        ArgumentException => 400,

                        KeyNotFoundException => 404,

                        DbUpdateConcurrencyException => 409,

                        DbUpdateException dbException
                            when dbException.InnerException is
                                SqlException
                            {
                                Number: 2601 or 2627
                            } => 409,

                        InvalidOperationException => 409,

                        HttpRequestException => 502,

                        OperationCanceledException => 504,

                        _ => 500
                    };

                    context.Response.StatusCode = statusCode;

                    await Results.Problem(
                        statusCode: statusCode,
                        title: statusCode >= 500
                            ? "Server əməliyyatı uğursuz oldu."
                            : exception?.Message)
                        .ExecuteAsync(context);
                });
            });


            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }
            else
            {
                app.UseHttpsRedirection();
            }


            app.UseCors("IdentityApplications");

            app.UseAuthentication();

            app.UseAuthorization();

            app.MapControllers();

            app.Run();
        }
    }
}