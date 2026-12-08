using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Exceptions;
using Atlas.Template.Core.Options;
using Atlas.Template.Services.Storage;
using Microsoft.Extensions.Options;
using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace Atlas.Template.UnitTests.Storage
{
    public class LocalFileStorageTests : IDisposable
    {
        private const string BaseUrl = "https://example.test";
        private const string SigningKey = "unit-test-url-signing-key-0123456789";

        private readonly string _root;
        private readonly StorageOptions _options;

        public LocalFileStorageTests()
        {
            _root = Path.Combine(Path.GetTempPath(), "atlas-local-storage-tests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_root);

            _options = new StorageOptions
            {
                BaseUrl = BaseUrl,
                UrlSigningKey = SigningKey
            };
        }

        [Fact]
        public async Task Upload_ThenOpenRead_ReturnsStoredContent()
        {
            var storage = CreateStorage(StorageVisibility.Private);
            var bytes = Encoding.UTF8.GetBytes("hello world");

            var stored = await UploadAsync(storage, bytes, "note.txt", "documents");

            Assert.NotEqual("note.txt", stored.FileName);
            Assert.EndsWith(".txt", stored.FileName);
            Assert.True(await storage.ExistsAsync(stored.FileName, "documents"));

            var content = await storage.OpenReadAsync(stored.FileName, "documents");
            Assert.NotNull(content);
            await using (content)
            {
                using var reader = new StreamReader(content!.Content);
                Assert.Equal("hello world", await reader.ReadToEndAsync());
            }
        }

        [Fact]
        public async Task Upload_GeneratesUniqueFileNames()
        {
            var storage = CreateStorage(StorageVisibility.Private);

            var first = await UploadAsync(storage, new byte[] { 1 }, "photo.png", "images");
            var second = await UploadAsync(storage, new byte[] { 1 }, "photo.png", "images");

            Assert.NotEqual(first.FileName, second.FileName);
        }

        [Fact]
        public async Task GetUrlAsync_Public_BuildsStaticFileUrl()
        {
            var storage = CreateStorage(StorageVisibility.Public);
            var stored = await UploadAsync(storage, new byte[] { 1 }, "photo.png", "UserImages");

            var url = await storage.GetUrlAsync(stored.FileName, "UserImages");

            Assert.StartsWith($"{BaseUrl}/files/UserImages/", url);
            Assert.EndsWith(Uri.EscapeDataString(stored.FileName), url);
        }

        [Fact]
        public async Task GetUrlAsync_Private_ReturnsSignedApiUrl()
        {
            var storage = CreateStorage(StorageVisibility.Private);
            var stored = await UploadAsync(storage, new byte[] { 1 }, "report.pdf", "documents");

            var url = await storage.GetUrlAsync(stored.FileName, "documents");

            Assert.StartsWith($"{BaseUrl}/api/v1/files/", url);

            var token = url[(url.LastIndexOf('/') + 1)..];
            var signer = new FileUrlSigner(Options.Create(_options));

            Assert.True(signer.TryValidate(token, out var payload));
            Assert.Equal("Local", payload!.VendorName);
            Assert.Equal("documents", payload.Folder);
            Assert.Equal(stored.FileName, payload.FileName);
        }

        [Fact]
        public async Task Delete_RemovesTheFile()
        {
            var storage = CreateStorage(StorageVisibility.Private);
            var stored = await UploadAsync(storage, new byte[] { 1 }, "temp.txt", "documents");

            await storage.DeleteAsync(stored.FileName, "documents");

            Assert.False(await storage.ExistsAsync(stored.FileName, "documents"));
        }

        [Fact]
        public async Task Upload_RejectsFileLargerThanConfiguredLimit()
        {
            var storage = CreateStorage(StorageVisibility.Private, maxFileSizeBytes: 4);

            await Assert.ThrowsAsync<BadRequestException>(
                () => UploadAsync(storage, new byte[] { 1, 2, 3, 4, 5 }, "big.txt", "documents"));
        }

        [Fact]
        public async Task Delete_RejectsPathTraversal()
        {
            var storage = CreateStorage(StorageVisibility.Private);

            await Assert.ThrowsAsync<BadRequestException>(
                () => storage.DeleteAsync("..", string.Empty));
        }

        [Fact]
        public async Task OpenRead_ReturnsNull_WhenFileDoesNotExist()
        {
            var storage = CreateStorage(StorageVisibility.Private);

            var content = await storage.OpenReadAsync("missing.txt", "documents");

            Assert.Null(content);
        }

        public void Dispose()
        {
            if (Directory.Exists(_root))
                Directory.Delete(_root, recursive: true);
        }

        private LocalFileStorage CreateStorage(
            StorageVisibility visibility,
            long maxFileSizeBytes = 10 * 1024 * 1024)
        {
            var location = new StorageLocationOptions
            {
                RootPath = _root,
                RequestPath = "/files",
                MaxFileSizeBytes = maxFileSizeBytes,
                UrlExpirationMinutes = 5
            };

            return new LocalFileStorage(
                "Local",
                visibility,
                location,
                _options,
                new FileUrlSigner(Options.Create(_options)));
        }

        private static async Task<Core.Models.StoredFile> UploadAsync(
            LocalFileStorage storage,
            byte[] bytes,
            string fileName,
            string folder)
        {
            using var stream = new MemoryStream(bytes);

            return await storage.UploadAsync(
                stream,
                fileName,
                "application/octet-stream",
                folder,
                bytes.Length);
        }
    }
}
