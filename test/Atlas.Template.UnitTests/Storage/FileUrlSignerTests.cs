using Atlas.Template.Core.Options;
using Atlas.Template.Services.Storage;
using Microsoft.Extensions.Options;
using System;

namespace Atlas.Template.UnitTests.Storage
{
    public class FileUrlSignerTests
    {
        private const string Key = "unit-test-url-signing-key-0123456789";

        [Fact]
        public void CreateToken_RoundTripsPayload()
        {
            var signer = CreateSigner(Key);

            var token = signer.CreateToken("Local", "UserImages", "avatar.png", TimeSpan.FromMinutes(5));

            Assert.True(signer.TryValidate(token, out var payload));
            Assert.NotNull(payload);
            Assert.Equal("Local", payload!.VendorName);
            Assert.Equal("UserImages", payload.Folder);
            Assert.Equal("avatar.png", payload.FileName);
            Assert.True(payload.ExpiresAt > DateTimeOffset.UtcNow);
        }

        [Fact]
        public void TryValidate_RejectsTamperedToken()
        {
            var signer = CreateSigner(Key);
            var token = signer.CreateToken("Local", "folder", "file.txt", TimeSpan.FromMinutes(5));

            var parts = token.Split('.');
            var tamperedPayload = parts[0][..^1] + (parts[0][^1] == 'A' ? 'B' : 'A');
            var tampered = $"{tamperedPayload}.{parts[1]}";

            Assert.False(signer.TryValidate(tampered, out var payload));
            Assert.Null(payload);
        }

        [Fact]
        public void TryValidate_RejectsTokenSignedWithAnotherKey()
        {
            var token = CreateSigner(Key).CreateToken("Local", "folder", "file.txt", TimeSpan.FromMinutes(5));

            Assert.False(CreateSigner("another-unit-test-signing-key-9876543210")
                .TryValidate(token, out _));
        }

        [Fact]
        public void TryValidate_RejectsExpiredToken()
        {
            var signer = CreateSigner(Key);
            var token = signer.CreateToken("Local", "folder", "file.txt", TimeSpan.FromSeconds(-10));

            Assert.False(signer.TryValidate(token, out _));
        }

        [Theory]
        [InlineData("")]
        [InlineData("not-a-token")]
        [InlineData("only-one-part.extra.parts")]
        public void TryValidate_RejectsMalformedToken(string token)
        {
            Assert.False(CreateSigner(Key).TryValidate(token, out _));
        }

        [Fact]
        public void CreateToken_Throws_WhenSigningKeyIsMissing()
        {
            var signer = CreateSigner(string.Empty);

            Assert.Throws<InvalidOperationException>(
                () => signer.CreateToken("Local", "folder", "file.txt", TimeSpan.FromMinutes(5)));
        }

        private static FileUrlSigner CreateSigner(string key)
            => new FileUrlSigner(Options.Create(new StorageOptions { UrlSigningKey = key }));
    }
}
