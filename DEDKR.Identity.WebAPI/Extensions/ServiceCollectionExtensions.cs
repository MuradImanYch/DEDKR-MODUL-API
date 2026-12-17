using DEDKR.Identity.WebAPI.Common.UnitOfWorks.Abstracts;
using DEDKR.Identity.WebAPI.Common.UnitOfWorks.Concretes;
using DEDKR.Identity.WebAPI.Repositories.Abstracts;
using DEDKR.Identity.WebAPI.Repositories.Abstracts.Application;
using DEDKR.Identity.WebAPI.Repositories.Abstracts.OutboxMessage;
using DEDKR.Identity.WebAPI.Repositories.Concretes;
using DEDKR.Identity.WebAPI.Repositories.Concretes.Application;
using DEDKR.Identity.WebAPI.Repositories.Concretes.OutboxMessage;
using DEDKR.Identity.WebAPI.Services.Abstracts;
using DEDKR.Identity.WebAPI.Services.Concretes;
using DEDKR.Identity.WebAPI.Workers;

namespace DEDKR.Identity.WebAPI.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddRepositories(
            this IServiceCollection services)
        {
            services.AddScoped<
                IApplicationReadRepository,
                ApplicationReadRepository>();

            services.AddScoped<
                IApplicationWriteRepository,
                ApplicationWriteRepository>();

            services.AddScoped<
                IOutboxMessageReadRepository,
                OutboxMessageReadRepository>();

            services.AddScoped<
                IOutboxMessageWriteRepository,
                OutboxMessageWriteRepository>();

            return services;
        }

        public static IServiceCollection AddUnitOfWork(
            this IServiceCollection services)
        {
            services.AddScoped<
                IUnitOfWork,
                UnitOfWork>();

            return services;
        }

        public static IServiceCollection AddServices(
            this IServiceCollection services)
        {
            services.AddHttpContextAccessor();
            services.AddMemoryCache();
            services.AddScoped<KeycloakPortalCatalog>();
            services.AddScoped<IUserManagementService, UserManagementService>();
            services.AddScoped<IRoleManagementService, RoleManagementService>();
            services.AddScoped<ApplicationProvisioningService>();

            services.AddScoped<
                ICurrentUserService,
                CurrentUserService>();

            services.AddScoped<
                IApplicationService,
                ApplicationService>();

            services.AddScoped<
                IOutboxMessageService,
                OutboxMessageService>();

            services.AddScoped<
                IApplicationSynchronizationService,
                ApplicationSynchronizationService>();

            services.AddHttpClient<
                IKeycloakService,
                KeycloakService>(client =>
                {
                    client.Timeout =
                        TimeSpan.FromSeconds(30);
                }).ConfigurePrimaryHttpMessageHandler(sp =>
                {
                    var config = sp.GetRequiredService<IConfiguration>();
                    return new HttpClientHandler { UseProxy = !config.GetValue<bool>("Keycloak:DirectAdminConnection") };
                });

            return services;
        }

        public static IServiceCollection AddWorkers(
            this IServiceCollection services)
        {
            services.AddHostedService<
                ApplicationSynchronizationWorker>();

            return services;
        }
    }
}