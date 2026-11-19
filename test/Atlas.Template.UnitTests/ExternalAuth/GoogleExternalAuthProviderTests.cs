using Atlas.Template.Core.Dtos.AccountDtos;
using Atlas.Template.Core.Exceptions;
using Atlas.Template.Core.Options;
using Atlas.Template.Services.ExternalAuth;
using Microsoft.Extensions.Options;
using System.Threading.Tasks;

namespace Atlas.Template.UnitTests.ExternalAuth
{
    public class GoogleExternalAuthProviderTests
    {
        private static GoogleExternalAuthProvider CreateProvider(bool enabled = true, string clientId = "client-id")
            => new(Options.Create(new GoogleAuthOptions { Enabled = enabled, ClientId = clientId }));

        [Fact]
        public void Name_IsGoogle()
        {
            Assert.Equal("Google", CreateProvider().Name);
        }

        [Fact]
        public void IsEnabled_ReflectsConfiguration()
        {
            Assert.True(CreateProvider(enabled: true).IsEnabled);
            Assert.False(CreateProvider(enabled: false).IsEnabled);
        }

        [Fact]
        public async Task ValidateAsync_ThrowsBadRequest_WhenIdTokenIsMissing()
        {
            var provider = CreateProvider();

            await Assert.ThrowsAsync<BadRequestException>(
                () => provider.ValidateAsync(new ExternalLoginDto { Provider = "Google" }));
        }

        [Fact]
        public async Task ValidateAsync_ThrowsBadRequest_WhenClientIdIsNotConfigured()
        {
            var provider = CreateProvider(clientId: "");

            await Assert.ThrowsAsync<BadRequestException>(
                () => provider.ValidateAsync(new ExternalLoginDto { Provider = "Google", IdToken = "some-token" }));
        }
    }
}
