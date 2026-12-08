using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Atlas.Template.Services.ApplicatoinServicesConfig
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services, IConfiguration config)
        {
            services.AddOptionsConfigurations(config);
            services.AddApplicationDbContextConfigurations();
            services.AddIdentityConfigurations();
            services.AddDataSeedersConfigurations();
            services.AddStorageConfigurations();
            services.AddCustomServicesConfigurations();
            services.AddRepositoriesConfigurations();
            services.AddMappingProfilesConfigurations();
            services.AddValidation();
            services.AddAuthenticationAndAuthorizationConfigurations(config);


            return services;
        }
    }
}
