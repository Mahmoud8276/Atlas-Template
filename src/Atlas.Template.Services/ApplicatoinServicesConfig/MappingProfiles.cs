using Microsoft.Extensions.DependencyInjection;

namespace Atlas.Template.Services.ApplicatoinServicesConfig
{
    public static class MappingProfiles
    {
        public static IServiceCollection AddMappingProfilesConfigurations(this IServiceCollection services)
        {
            // User image URLs are resolved per storage destination at read time
            // (see UserDetailsMapping); no static URL mapping belongs here.
            return services;
        }
    }
}
