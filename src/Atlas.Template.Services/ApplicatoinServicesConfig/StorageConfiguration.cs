using Atlas.Template.Core.Interfaces;
using Atlas.Template.Services.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace Atlas.Template.Services.ApplicatoinServicesConfig
{
    public static class StorageConfiguration
    {
        /// <summary>
        /// Registers the storage resolver and the signer used by private local
        /// links. The concrete backend is constructed per vendor/visibility from
        /// the strongly typed StorageOptions bound in AddOptionsConfigurations.
        /// </summary>
        public static IServiceCollection AddStorageConfigurations(this IServiceCollection services)
        {
            services.AddSingleton<IFileUrlSigner, FileUrlSigner>();
            services.AddSingleton<S3ClientFactory>();
            services.AddSingleton<IStorageResolver, StorageResolver>();

            return services;
        }
    }
}
