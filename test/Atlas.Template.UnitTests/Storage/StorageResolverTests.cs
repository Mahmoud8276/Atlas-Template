using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Interfaces;
using Atlas.Template.Core.Options;
using Atlas.Template.Services.Storage;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;
using System.IO;

namespace Atlas.Template.UnitTests.Storage
{
    public class StorageResolverTests
    {
        [Fact]
        public void Get_ResolvesLocalPublicAndPrivateDestinations()
        {
            var resolver = CreateResolver(Options());

            var publicStorage = resolver.Get(StorageVendor.Local, StorageVisibility.Public);
            var privateStorage = resolver.Get(StorageVendor.Local, StorageVisibility.Private);

            Assert.IsType<LocalFileStorage>(publicStorage);
            Assert.IsType<LocalFileStorage>(privateStorage);
            Assert.Equal(StorageVisibility.Public, publicStorage.Visibility);
            Assert.Equal(StorageVisibility.Private, privateStorage.Visibility);
        }

        [Fact]
        public void Get_ResolvesS3Destination()
        {
            var resolver = CreateResolver(Options());

            var storage = resolver.Get(StorageVendor.Backblaze, StorageVisibility.Private);

            Assert.IsType<S3FileStorage>(storage);
            Assert.Equal("Backblaze", storage.VendorName);
            Assert.Equal(StorageVisibility.Private, storage.Visibility);
        }

        [Fact]
        public void Get_CachesOneInstancePerVendorAndVisibility()
        {
            var resolver = CreateResolver(Options());

            var first = resolver.Get(StorageVendor.Local, StorageVisibility.Private);
            var second = resolver.Get(StorageVendor.Local, StorageVisibility.Private);

            Assert.Same(first, second);
        }

        [Fact]
        public void Get_StringOverload_IsCaseInsensitive()
        {
            var resolver = CreateResolver(Options());

            var byEnum = resolver.Get(StorageVendor.Local, StorageVisibility.Public);
            var byName = resolver.Get("local", StorageVisibility.Public);

            Assert.Same(byEnum, byName);
        }

        [Fact]
        public void Get_Throws_WhenVendorIsNotConfigured()
        {
            var resolver = CreateResolver(Options());

            Assert.Throws<InvalidOperationException>(
                () => resolver.Get(StorageVendor.Idrive, StorageVisibility.Public));
        }

        [Fact]
        public void Get_Throws_WhenVisibilityIsNotConfigured()
        {
            var resolver = CreateResolver(PrivateOnlyOptions());

            Assert.Throws<InvalidOperationException>(
                () => resolver.Get(StorageVendor.Local, StorageVisibility.Public));
        }

        private static StorageResolver CreateResolver(StorageOptions options)
        {
            var services = new ServiceCollection();
            services.AddSingleton<IFileUrlSigner>(new FileUrlSigner(Microsoft.Extensions.Options.Options.Create(options)));

            return new StorageResolver(
                services.BuildServiceProvider(),
                Microsoft.Extensions.Options.Options.Create(options),
                new S3ClientFactory());
        }

        private static StorageOptions Options()
        {
            var options = new StorageOptions
            {
                BaseUrl = "https://example.test",
                UrlSigningKey = "unit-test-url-signing-key-0123456789"
            };

            options.Vendors["Local"] = new StorageVendorOptions
            {
                Provider = FileStorageProvider.Local,
                Public = new StorageLocationOptions
                {
                    RootPath = Path.Combine(Path.GetTempPath(), "atlas-resolver-tests", "public"),
                    RequestPath = "/files"
                },
                Private = new StorageLocationOptions
                {
                    RootPath = Path.Combine(Path.GetTempPath(), "atlas-resolver-tests", "private")
                }
            };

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

        private static StorageOptions PrivateOnlyOptions()
        {
            var options = Options();
            options.Vendors["Local"].Public = new StorageLocationOptions();

            return options;
        }
    }
}
