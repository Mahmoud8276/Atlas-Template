using Atlas.Template.Core.Interfaces;
using Atlas.Template.Services.ExternalAuth;
using Atlas.Template.Services.IServices;
using Atlas.Template.Services.Services;
using Microsoft.Extensions.DependencyInjection;
using System.Linq;

namespace Atlas.Template.Services.ApplicatoinServicesConfig
{
    public static class CustomServices
    {
        public static IServiceCollection AddCustomServicesConfigurations(this IServiceCollection services)
        {

             services.AddScoped<ITokenService, TokenService>();
             services.AddScoped<IAccountService, AccountService>();
             services.AddScoped<IEmailService, EmailService>();
             services.AddScoped<IUserService, UserService>();

            services.AddHttpClient();
            services.AddExternalAuthProvidersConfigurations();

            return services;
        }

        /// <summary>
        /// Registers every <see cref="IExternalAuthProvider"/> found in this assembly,
        /// mirroring how data seeders are discovered. Adding a new provider is therefore
        /// just dropping a new implementation in the project.
        /// </summary>
        private static IServiceCollection AddExternalAuthProvidersConfigurations(this IServiceCollection services)
        {
            var servicesAssembly = typeof(CustomServices).Assembly;

            var providerTypes = servicesAssembly
                                    .GetTypes()
                                    .Where(type => typeof(IExternalAuthProvider).IsAssignableFrom(type)
                                                   && !type.IsInterface
                                                   && !type.IsAbstract);

            foreach (var providerType in providerTypes)
                services.AddScoped(typeof(IExternalAuthProvider), providerType);

            services.AddScoped<IExternalAuthProviderResolver, ExternalAuthProviderResolver>();

            return services;
        }
    }
}
