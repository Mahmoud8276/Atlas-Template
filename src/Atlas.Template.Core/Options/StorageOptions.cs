using Atlas.Template.Core.Enums;
using System;
using System.Collections.Generic;

namespace Atlas.Template.Core.Options
{
    /// <summary>
    /// Configuration for the storage layer, bound from the "Storage" section.
    /// Every vendor declares how it connects plus its public and/or private
    /// destination. The vendor and visibility are selected in code at the call
    /// site, never inferred from a file's type or extension.
    /// </summary>
    public class StorageOptions
    {
        /// <summary>
        /// The application's base URL. Used to build local file URLs and the
        /// signed private download links. Also reused for email links.
        /// </summary>
        public string BaseUrl { get; set; } = string.Empty;

        /// <summary>
        /// HMAC key used to sign private local download links. Required whenever
        /// any vendor configures a local private destination.
        /// </summary>
        public string UrlSigningKey { get; set; } = string.Empty;

        /// <summary>
        /// Configured vendors keyed by name (case-insensitive), e.g. "Local",
        /// "Backblaze", "Idrive". Vendors only need the public and/or private
        /// destination they actually use.
        /// </summary>
        public Dictionary<string, StorageVendorOptions> Vendors { get; set; }
            = new Dictionary<string, StorageVendorOptions>(StringComparer.OrdinalIgnoreCase);
    }

    public class StorageVendorOptions
    {
        public FileStorageProvider Provider { get; set; }

        /// <summary>Connection settings shared by this vendor's destinations.</summary>
        public S3ConnectionOptions S3 { get; set; } = new S3ConnectionOptions();

        /// <summary>Destination used for publicly readable files.</summary>
        public StorageLocationOptions Public { get; set; } = new StorageLocationOptions();

        /// <summary>Destination used for private files.</summary>
        public StorageLocationOptions Private { get; set; } = new StorageLocationOptions();
    }

    /// <summary>
    /// Connection settings for an S3-compatible vendor. Leave the access key
    /// and secret empty to use the default AWS credential chain.
    /// </summary>
    public class S3ConnectionOptions
    {
        public string Region { get; set; } = string.Empty;

        /// <summary>
        /// Optional custom endpoint for S3-compatible services such as
        /// Backblaze B2, IDrive e2, MinIO, R2 or Spaces. Empty means AWS S3.
        /// </summary>
        public string? ServiceUrl { get; set; }

        /// <summary>Use path-style addressing (needed by some MinIO setups).</summary>
        public bool ForcePathStyle { get; set; }

        public string? AccessKey { get; set; }
        public string? SecretKey { get; set; }
        public string? SessionToken { get; set; }

        /// <summary>
        /// Compatibility escape hatch for providers that reject the SDK's
        /// default payload signing/checksum behaviour.
        /// </summary>
        public bool DisablePayloadSigning { get; set; }
    }

    /// <summary>
    /// One destination for a vendor. Local destinations use the path settings;
    /// S3 destinations use the bucket settings.
    /// </summary>
    public class StorageLocationOptions
    {
        // Local settings

        /// <summary>
        /// Root directory. Relative paths are resolved from the process working
        /// directory. Public roots must live under wwwroot; private roots must not.
        /// </summary>
        public string? RootPath { get; set; }

        /// <summary>Public request path served by the static file middleware.</summary>
        public string? RequestPath { get; set; }

        // S3 settings

        public string? BucketName { get; set; }
        public string? KeyPrefix { get; set; }

        /// <summary>Public base URL (bucket URL or CDN) for public objects.</summary>
        public string? PublicBaseUrl { get; set; }

        // Shared settings

        /// <summary>
        /// Lifetime of presigned S3 URLs and signed local private URLs.
        /// </summary>
        public int UrlExpirationMinutes { get; set; } = 15;

        public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024;

        public bool HasLocalDestination
            => !string.IsNullOrWhiteSpace(RootPath);

        public bool HasS3Destination
            => !string.IsNullOrWhiteSpace(BucketName);
    }
}
