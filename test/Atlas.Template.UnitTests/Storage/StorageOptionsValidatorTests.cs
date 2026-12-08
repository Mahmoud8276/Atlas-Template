using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Options;
using Atlas.Template.Services.ApplicatoinServicesConfig;
using Microsoft.Extensions.Options;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Atlas.Template.UnitTests.Storage
{
    public class StorageOptionsValidatorTests
    {
        private static readonly string SigningKey = new('k', 40);

        [Fact]
        public void Validator_AcceptsValidLocalConfiguration()
        {
            var result = Validate(ValidLocal());

            Assert.True(result.Succeeded, Describe(result));
        }

        [Fact]
        public void Validator_AcceptsValidS3Configuration()
        {
            var result = Validate(ValidS3());

            Assert.True(result.Succeeded, Describe(result));
        }

        [Fact]
        public void Validator_AcceptsPrivateOnlyS3Configuration()
        {
            var options = ValidS3();
            options.Vendors["Backblaze"].Public = new StorageLocationOptions();

            var result = Validate(options);

            Assert.True(result.Succeeded, Describe(result));
        }

        [Fact]
        public void Validator_RejectsMissingVendors()
        {
            var result = Validate(new StorageOptions());

            Assert.True(result.Failed);
            Assert.Contains("at least one", Describe(result), System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_RejectsPublicRootOutsideWwwRoot()
        {
            var options = ValidLocal();
            options.Vendors["Local"].Public.RootPath = "storage/public";

            var result = Validate(options);

            Assert.True(result.Failed);
            Assert.Contains("inside wwwroot", Describe(result), System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_RejectsPrivateRootInsideWwwRoot()
        {
            var options = ValidLocal();
            options.Vendors["Local"].Private.RootPath = Path.Combine("wwwroot", "private");

            var result = Validate(options);

            Assert.True(result.Failed);
            Assert.Contains("must not be inside wwwroot", Describe(result), System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_RejectsSamePublicAndPrivateRoot()
        {
            var options = ValidLocal();
            options.Vendors["Local"].Private.RootPath = options.Vendors["Local"].Public.RootPath!;

            var result = Validate(options);

            Assert.True(result.Failed);
            Assert.Contains("must be different", Describe(result), System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_RequiresBaseUrl_ForLocalDestinations()
        {
            var options = ValidLocal();
            options.BaseUrl = string.Empty;

            var result = Validate(options);

            Assert.True(result.Failed);
            Assert.Contains("BaseUrl is required", Describe(result), System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_RequiresSigningKey_ForLocalPrivateDestination()
        {
            var options = ValidLocal();
            options.UrlSigningKey = string.Empty;

            var result = Validate(options);

            Assert.True(result.Failed);
            Assert.Contains("UrlSigningKey is required", Describe(result), System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_RejectsShortSigningKey()
        {
            var options = ValidLocal();
            options.UrlSigningKey = "too-short";

            var result = Validate(options);

            Assert.True(result.Failed);
            Assert.Contains("at least 32", Describe(result), System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_RejectsPublicRequestPathWithoutLeadingSlash()
        {
            var options = ValidLocal();
            options.Vendors["Local"].Public.RequestPath = "files";

            var result = Validate(options);

            Assert.True(result.Failed);
            Assert.Contains("must start with '/'", Describe(result), System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_RejectsNonPositiveLimits()
        {
            var options = ValidLocal();
            options.Vendors["Local"].Public.MaxFileSizeBytes = 0;
            options.Vendors["Local"].Private.UrlExpirationMinutes = 0;

            var result = Validate(options);

            Assert.True(result.Failed);
            var failures = Describe(result);
            Assert.Contains("MaxFileSizeBytes", failures, System.StringComparison.OrdinalIgnoreCase);
            Assert.Contains("UrlExpirationMinutes", failures, System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_RejectsUndefinedProvider()
        {
            var options = ValidLocal();
            options.Vendors["Local"].Provider = (FileStorageProvider)999;

            var result = Validate(options);

            Assert.True(result.Failed);
            Assert.Contains("not supported", Describe(result), System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_RejectsS3WithoutRegion()
        {
            var options = ValidS3();
            options.Vendors["Backblaze"].S3.Region = string.Empty;

            var result = Validate(options);

            Assert.True(result.Failed);
            Assert.Contains("Region is required", Describe(result), System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_RejectsHalfConfiguredS3Credentials()
        {
            var options = ValidS3();
            options.Vendors["Backblaze"].S3.SecretKey = null;

            var result = Validate(options);

            Assert.True(result.Failed);
            Assert.Contains("both be set or both be empty", Describe(result), System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_RejectsSameS3Bucket()
        {
            var options = ValidS3();
            options.Vendors["Backblaze"].Private.BucketName = options.Vendors["Backblaze"].Public.BucketName;

            var result = Validate(options);

            Assert.True(result.Failed);
            Assert.Contains("must be different", Describe(result), System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_RequiresPublicBaseUrl_ForPublicS3Destination()
        {
            var options = ValidS3();
            options.Vendors["Backblaze"].Public.PublicBaseUrl = null;

            var result = Validate(options);

            Assert.True(result.Failed);
            Assert.Contains("PublicBaseUrl is required", Describe(result), System.StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_RejectsInvalidS3ServiceUrl()
        {
            var options = ValidS3();
            options.Vendors["Backblaze"].S3.ServiceUrl = "not-a-url";

            var result = Validate(options);

            Assert.True(result.Failed);
            Assert.Contains("ServiceUrl", Describe(result), System.StringComparison.OrdinalIgnoreCase);
        }

        private static ValidateOptionsResult Validate(StorageOptions options)
            => new StorageOptionsValidator().Validate(null, options);

        private static string Describe(ValidateOptionsResult result)
            => string.Join(" ", result.Failures ?? Enumerable.Empty<string>());

        private static StorageOptions ValidLocal()
        {
            var options = new StorageOptions
            {
                BaseUrl = "https://example.test",
                UrlSigningKey = SigningKey
            };

            options.Vendors["Local"] = new StorageVendorOptions
            {
                Provider = FileStorageProvider.Local,
                Public = new StorageLocationOptions
                {
                    RootPath = Path.Combine("wwwroot", "files"),
                    RequestPath = "/files"
                },
                Private = new StorageLocationOptions
                {
                    RootPath = Path.Combine("storage", "private")
                }
            };

            return options;
        }

        private static StorageOptions ValidS3()
        {
            var options = new StorageOptions();

            options.Vendors["Backblaze"] = new StorageVendorOptions
            {
                Provider = FileStorageProvider.S3,
                S3 = new S3ConnectionOptions
                {
                    Region = "us-west-004",
                    ServiceUrl = "https://s3.us-west-004.backblazeb2.com",
                    AccessKey = "access",
                    SecretKey = "secret"
                },
                Public = new StorageLocationOptions
                {
                    BucketName = "atlas-public",
                    PublicBaseUrl = "https://cdn.example.test"
                },
                Private = new StorageLocationOptions
                {
                    BucketName = "atlas-private"
                }
            };

            return options;
        }
    }
}
