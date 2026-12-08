using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Interfaces;
using Atlas.Template.Core.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Concurrent;

namespace Atlas.Template.Services.Storage
{
    /// <summary>
    /// Resolves a storage destination for an explicitly chosen vendor and
    /// visibility, caching one instance per pair. Instances are stateless and
    /// safe to reuse for the lifetime of the application.
    /// </summary>
    public sealed class StorageResolver : IStorageResolver
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IOptions<StorageOptions> _options;
        private readonly S3ClientFactory _s3ClientFactory;
        private readonly ConcurrentDictionary<(string VendorName, StorageVisibility Visibility), IFileStorage> _cache
            = new ConcurrentDictionary<(string VendorName, StorageVisibility Visibility), IFileStorage>();

        public StorageResolver(
            IServiceProvider serviceProvider,
            IOptions<StorageOptions> options,
            S3ClientFactory s3ClientFactory)
        {
            _serviceProvider = serviceProvider;
            _options = options;
            _s3ClientFactory = s3ClientFactory;
        }

        public IFileStorage Get(StorageVendor vendor, StorageVisibility visibility)
            => Get(vendor.ToString(), visibility);

        public IFileStorage Get(string vendor, StorageVisibility visibility)
        {
            if (string.IsNullOrWhiteSpace(vendor))
                throw new ArgumentException("A storage vendor name is required.", nameof(vendor));

            var normalized = vendor.Trim();
            var key = (normalized.ToUpperInvariant(), visibility);

            return _cache.GetOrAdd(key, _ => Create(normalized, visibility));
        }

        private IFileStorage Create(string vendorName, StorageVisibility visibility)
        {
            var options = _options.Value;

            if (!options.Vendors.TryGetValue(vendorName, out var vendor))
                throw new InvalidOperationException(
                    $"Storage vendor '{vendorName}' is not configured under Storage:Vendors.");

            var location = visibility == StorageVisibility.Public
                ? vendor.Public
                : vendor.Private;

            if (location is null)
                throw new InvalidOperationException(
                    $"Storage vendor '{vendorName}' has no {visibility} destination configured.");

            var configured = vendor.Provider switch
            {
                FileStorageProvider.Local => location.HasLocalDestination,
                FileStorageProvider.S3 => location.HasS3Destination,
                _ => false
            };

            if (!configured)
                throw new InvalidOperationException(
                    $"Storage vendor '{vendorName}' does not configure a {visibility} destination.");

            return vendor.Provider switch
            {
                FileStorageProvider.Local => new LocalFileStorage(
                    vendorName,
                    visibility,
                    location,
                    options,
                    _serviceProvider.GetRequiredService<IFileUrlSigner>()),

                FileStorageProvider.S3 => new S3FileStorage(
                    vendorName,
                    visibility,
                    location,
                    vendor.S3,
                    _s3ClientFactory.GetClient(vendorName, vendor.S3)),

                _ => throw new InvalidOperationException(
                    $"Storage provider '{vendor.Provider}' is not supported.")
            };
        }
    }
}
