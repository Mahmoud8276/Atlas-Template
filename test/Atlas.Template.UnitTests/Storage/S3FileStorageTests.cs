using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Exceptions;
using Atlas.Template.Core.Options;
using Atlas.Template.Services.Storage;
using System;
using System.Threading.Tasks;

namespace Atlas.Template.UnitTests.Storage
{
    public class S3FileStorageTests
    {
        [Fact]
        public async Task GetUrlAsync_Public_BuildsCdnUrlWithPrefix()
        {
            var storage = CreateStorage(StorageVisibility.Public, publicBaseUrl: "https://cdn.example.test/base/");

            var url = await storage.GetUrlAsync("a b.png", "images");

            Assert.Equal("https://cdn.example.test/base/prefix/images/a%20b.png", url);
        }

        [Fact]
        public async Task GetUrlAsync_Private_ReturnsPresignedUrl()
        {
            var storage = CreateStorage(StorageVisibility.Private);

            var url = await storage.GetUrlAsync("report.pdf", "documents");

            Assert.StartsWith("https://", url);
            Assert.Contains("atlas-bucket", url);
            Assert.Contains("prefix/documents/report.pdf", url);
            Assert.Contains("X-Amz-Signature", url);
        }

        [Fact]
        public async Task GetUrlAsync_RequiresFileName()
        {
            var storage = CreateStorage(StorageVisibility.Private);

            await Assert.ThrowsAsync<BadRequestException>(
                () => storage.GetUrlAsync(string.Empty, "documents"));
        }

        [Fact]
        public void Constructor_RequiresBucket()
        {
            var location = new StorageLocationOptions { PublicBaseUrl = "https://cdn.example.test" };

            Assert.Throws<InvalidOperationException>(
                () => new S3FileStorage(
                    "Backblaze",
                    StorageVisibility.Private,
                    location,
                    new S3ConnectionOptions { Region = "us-west-2" },
                    CreateClient()));
        }

        private static S3FileStorage CreateStorage(
            StorageVisibility visibility,
            string? publicBaseUrl = "https://cdn.example.test")
        {
            var location = new StorageLocationOptions
            {
                BucketName = "atlas-bucket",
                KeyPrefix = "prefix",
                PublicBaseUrl = publicBaseUrl,
                UrlExpirationMinutes = 5
            };

            return new S3FileStorage(
                "Backblaze",
                visibility,
                location,
                new S3ConnectionOptions { Region = "us-west-2" },
                CreateClient());
        }

        private static IAmazonS3 CreateClient()
            => new AmazonS3Client(
                new BasicAWSCredentials("access", "secret"),
                new AmazonS3Config { RegionEndpoint = RegionEndpoint.USWest2 });
    }
}
