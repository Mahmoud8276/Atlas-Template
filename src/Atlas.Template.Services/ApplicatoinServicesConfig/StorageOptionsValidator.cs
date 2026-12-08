using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Options;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Atlas.Template.Services.ApplicatoinServicesConfig
{
    /// <summary>
    /// Fails fast when a configured storage vendor or destination is incomplete,
    /// unsafe, or ambiguous. Every configured vendor is validated, not just the
    /// one a particular service happens to use.
    /// </summary>
    public sealed class StorageOptionsValidator : IValidateOptions<StorageOptions>
    {
        private const int MinimumSigningKeyLength = 32;

        public ValidateOptionsResult Validate(string? name, StorageOptions options)
        {
            var failures = new List<string>();

            if (options is null)
                return ValidateOptionsResult.Fail("The 'Storage' configuration section is missing.");

            if (options.Vendors is null || options.Vendors.Count == 0)
                failures.Add("Storage:Vendors must contain at least one configured vendor.");

            if (!string.IsNullOrWhiteSpace(options.BaseUrl) && !IsAbsoluteHttpUrl(options.BaseUrl))
                failures.Add("Storage:BaseUrl must be an absolute http(s) URL.");

            var webRoot = FullPath(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"));
            var anyLocalDestination = false;
            var anyLocalPrivate = false;

            foreach (var (vendorName, vendor) in options.Vendors ?? new Dictionary<string, StorageVendorOptions>())
            {
                if (string.IsNullOrWhiteSpace(vendorName))
                {
                    failures.Add("A Storage:Vendors entry has an empty name.");
                    continue;
                }

                if (vendor is null)
                {
                    failures.Add($"Storage:Vendors:{vendorName} is empty.");
                    continue;
                }

                if (!Enum.IsDefined(vendor.Provider))
                {
                    failures.Add($"Storage:Vendors:{vendorName}:Provider value '{vendor.Provider}' is not supported.");
                    continue;
                }

                var publicConfigured = IsDestinationConfigured(vendor.Provider, vendor.Public);
                var privateConfigured = IsDestinationConfigured(vendor.Provider, vendor.Private);

                if (!publicConfigured && !privateConfigured)
                    failures.Add($"Storage:Vendors:{vendorName} must configure a Public and/or Private destination.");

                ValidateCommon(vendorName, "Public", vendor.Public, publicConfigured, failures);
                ValidateCommon(vendorName, "Private", vendor.Private, privateConfigured, failures);

                if (vendor.Provider == FileStorageProvider.Local)
                {
                    if (publicConfigured || privateConfigured)
                        anyLocalDestination = true;

                    ValidateLocal(vendorName, "Public", vendor.Public, publicConfigured, webRoot, failures);
                    ValidateLocal(vendorName, "Private", vendor.Private, privateConfigured, webRoot, failures);

                    if (publicConfigured && privateConfigured)
                    {
                        var publicRoot = ResolvePath(vendor.Public.RootPath!);
                        var privateRoot = ResolvePath(vendor.Private.RootPath!);

                        if (string.Equals(publicRoot, privateRoot, StringComparison.OrdinalIgnoreCase))
                            failures.Add($"Storage:Vendors:{vendorName} public and private roots must be different.");

                        if (IsUnder(privateRoot, webRoot))
                            failures.Add($"Storage:Vendors:{vendorName}:Private:RootPath must not be inside wwwroot; private files would be publicly served.");
                    }

                    if (privateConfigured)
                        anyLocalPrivate = true;
                }
                else if (vendor.Provider == FileStorageProvider.S3)
                {
                    ValidateS3(vendorName, vendor, publicConfigured, privateConfigured, failures);
                }
            }

            if (anyLocalDestination && string.IsNullOrWhiteSpace(options.BaseUrl))
                failures.Add("Storage:BaseUrl is required when a local storage destination is configured.");

            if (anyLocalPrivate)
            {
                if (string.IsNullOrWhiteSpace(options.UrlSigningKey))
                    failures.Add("Storage:UrlSigningKey is required when a local private destination is configured.");
                else if (options.UrlSigningKey.Length < MinimumSigningKeyLength)
                    failures.Add($"Storage:UrlSigningKey must be at least {MinimumSigningKeyLength} characters long.");
            }

            return failures.Count == 0
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail(failures);
        }

        private static void ValidateCommon(
            string vendorName,
            string side,
            StorageLocationOptions? location,
            bool configured,
            List<string> failures)
        {
            if (!configured || location is null)
                return;

            if (location.MaxFileSizeBytes <= 0)
                failures.Add($"Storage:Vendors:{vendorName}:{side}:MaxFileSizeBytes must be greater than zero.");

            if (location.UrlExpirationMinutes <= 0)
                failures.Add($"Storage:Vendors:{vendorName}:{side}:UrlExpirationMinutes must be greater than zero.");
        }

        private static void ValidateLocal(
            string vendorName,
            string side,
            StorageLocationOptions? location,
            bool configured,
            string webRoot,
            List<string> failures)
        {
            if (!configured || location is null)
                return;

            if (string.IsNullOrWhiteSpace(location.RootPath))
            {
                failures.Add($"Storage:Vendors:{vendorName}:{side}:RootPath is required for local storage.");
                return;
            }

            var root = ResolvePath(location.RootPath);

            if (side == "Public")
            {
                if (string.IsNullOrWhiteSpace(location.RequestPath))
                    failures.Add($"Storage:Vendors:{vendorName}:Public:RequestPath is required for local public storage.");
                else if (!location.RequestPath.StartsWith('/'))
                    failures.Add($"Storage:Vendors:{vendorName}:Public:RequestPath must start with '/'.");

                if (!IsUnder(root, webRoot))
                    failures.Add($"Storage:Vendors:{vendorName}:Public:RootPath must be inside wwwroot so it can be served statically.");
            }
            else if (IsUnder(root, webRoot))
            {
                failures.Add($"Storage:Vendors:{vendorName}:Private:RootPath must not be inside wwwroot; private files would be publicly served.");
            }
        }

        private static void ValidateS3(
            string vendorName,
            StorageVendorOptions vendor,
            bool publicConfigured,
            bool privateConfigured,
            List<string> failures)
        {
            var connection = vendor.S3;

            if (connection is null)
            {
                failures.Add($"Storage:Vendors:{vendorName}:S3 is required for an S3 provider.");
                return;
            }

            if (string.IsNullOrWhiteSpace(connection.Region))
                failures.Add($"Storage:Vendors:{vendorName}:S3:Region is required.");

            var hasAccessKey = !string.IsNullOrWhiteSpace(connection.AccessKey);
            var hasSecretKey = !string.IsNullOrWhiteSpace(connection.SecretKey);

            if (hasAccessKey != hasSecretKey)
                failures.Add($"Storage:Vendors:{vendorName}:S3:AccessKey and SecretKey must both be set or both be empty.");

            if (!string.IsNullOrWhiteSpace(connection.ServiceUrl) && !IsAbsoluteHttpUrl(connection.ServiceUrl))
                failures.Add($"Storage:Vendors:{vendorName}:S3:ServiceUrl must be an absolute http(s) URL.");

            if (publicConfigured)
            {
                if (string.IsNullOrWhiteSpace(vendor.Public.BucketName))
                    failures.Add($"Storage:Vendors:{vendorName}:Public:BucketName is required for S3 storage.");

                if (string.IsNullOrWhiteSpace(vendor.Public.PublicBaseUrl))
                    failures.Add($"Storage:Vendors:{vendorName}:Public:PublicBaseUrl is required for public S3 storage.");
                else if (!IsAbsoluteHttpUrl(vendor.Public.PublicBaseUrl))
                    failures.Add($"Storage:Vendors:{vendorName}:Public:PublicBaseUrl must be an absolute http(s) URL.");
            }

            if (privateConfigured && string.IsNullOrWhiteSpace(vendor.Private.BucketName))
                failures.Add($"Storage:Vendors:{vendorName}:Private:BucketName is required for S3 storage.");

            if (publicConfigured && privateConfigured
                && string.Equals(vendor.Public.BucketName, vendor.Private.BucketName, StringComparison.OrdinalIgnoreCase))
            {
                failures.Add($"Storage:Vendors:{vendorName}:Public and Private bucket names must be different; a public bucket would expose private objects.");
            }
        }

        private static bool IsDestinationConfigured(FileStorageProvider provider, StorageLocationOptions? location)
        {
            if (location is null)
                return false;

            return provider switch
            {
                FileStorageProvider.Local => !string.IsNullOrWhiteSpace(location.RootPath),
                FileStorageProvider.S3 => !string.IsNullOrWhiteSpace(location.BucketName),
                _ => false
            };
        }

        private static bool IsAbsoluteHttpUrl(string value)
            => Uri.TryCreate(value, UriKind.Absolute, out var uri)
               && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

        private static string ResolvePath(string path)
            => FullPath(Path.IsPathRooted(path)
                ? path
                : Path.Combine(Directory.GetCurrentDirectory(), path));

        private static string FullPath(string path)
        {
            var full = Path.GetFullPath(path);
            var trimmed = full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return trimmed.Length == 0 ? full : trimmed;
        }

        private static bool IsUnder(string path, string root)
        {
            var comparison = StringComparison.OrdinalIgnoreCase;
            return string.Equals(path, root, comparison)
                   || path.StartsWith(root + Path.DirectorySeparatorChar, comparison);
        }
    }
}
