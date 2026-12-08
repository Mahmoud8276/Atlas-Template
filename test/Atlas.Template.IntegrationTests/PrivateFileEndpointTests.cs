using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace Atlas.Template.IntegrationTests
{
    /// <summary>
    /// Exercises the anonymous signed download endpoint against real local
    /// storage: the token is the capability, and it must expire and resist
    /// tampering.
    /// </summary>
    public class PrivateFileEndpointTests
    {
        [Fact]
        public async Task SignedUrl_DownloadsPrivateFile()
        {
            using var factory = new IntegrationTestFactory();
            var client = factory.CreateClient();

            var storage = factory.Services.GetRequiredService<IStorageResolver>()
                .Get(StorageVendor.Local, StorageVisibility.Private);
            var folder = $"IntegrationTests/{Guid.NewGuid():N}";
            var bytes = Encoding.UTF8.GetBytes("private test payload");
            Atlas.Template.Core.Models.StoredFile? stored = null;

            try
            {
                using var stream = new MemoryStream(bytes);
                stored = await storage.UploadAsync(stream, "secret.txt", "text/plain", folder, bytes.Length);

                var url = await storage.GetUrlAsync(stored.FileName, folder);
                var response = await client.GetAsync(new Uri(url).PathAndQuery);

                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                Assert.Equal(bytes, await response.Content.ReadAsByteArrayAsync());
                Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
                var cacheControl = response.Headers.CacheControl?.ToString();
                Assert.Contains("no-store", cacheControl);
                Assert.Contains("private", cacheControl);
                Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
            }
            finally
            {
                if (stored is not null)
                    await storage.DeleteAsync(stored.FileName, folder);
            }
        }

        [Fact]
        public async Task TamperedToken_ReturnsUnauthorized()
        {
            using var factory = new IntegrationTestFactory();
            var client = factory.CreateClient();

            var token = factory.Services.GetRequiredService<IFileUrlSigner>()
                .CreateToken("Local", "folder", "file.txt", TimeSpan.FromMinutes(5));
            var parts = token.Split('.');
            var tampered = (parts[0][0] == 'A' ? 'B' : 'A') + parts[0][1..] + "." + parts[1];

            var response = await client.GetAsync($"/api/v1/files/{tampered}");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task MalformedToken_ReturnsUnauthorized()
        {
            using var factory = new IntegrationTestFactory();
            var client = factory.CreateClient();

            var response = await client.GetAsync("/api/v1/files/not-a-token");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }

        [Fact]
        public async Task ValidTokenForMissingFile_ReturnsNotFound()
        {
            using var factory = new IntegrationTestFactory();
            var client = factory.CreateClient();

            var token = factory.Services.GetRequiredService<IFileUrlSigner>()
                .CreateToken("Local", "missing", "missing.txt", TimeSpan.FromMinutes(5));

            var response = await client.GetAsync($"/api/v1/files/{token}");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
    }
}
