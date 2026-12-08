using Atlas.Template.Core.Options;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Atlas.Template.Services.ApplicatoinServicesConfig
{
    public static class Options
    {
        public static IServiceCollection AddOptionsConfigurations(
            this IServiceCollection services, 
            IConfiguration configuration)
        {
            services.AddOptions<DatabaseOptions>()
                    .Bind(configuration.GetSection("Database"))
                    .ValidateOnStart();
            services.AddSingleton<IValidateOptions<DatabaseOptions>, DatabaseOptionsValidator>();

            services.AddOptions<StorageOptions>()
                    .Bind(configuration.GetSection("Storage"))
                    .ValidateOnStart();
            services.AddSingleton<IValidateOptions<StorageOptions>, StorageOptionsValidator>();

            services.Configure<EmailOptions>(configuration.GetSection("Email"));
            services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
            services.Configure<GoogleAuthOptions>(configuration.GetSection("Authentication:Google"));
            services.Configure<FacebookAuthOptions>(configuration.GetSection("Authentication:Facebook"));

            return services;
        }
    }
}
