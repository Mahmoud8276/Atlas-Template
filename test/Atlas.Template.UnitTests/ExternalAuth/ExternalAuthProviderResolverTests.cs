using Atlas.Template.Core.Dtos.AccountDtos;
using Atlas.Template.Core.Exceptions;
using Atlas.Template.Core.Interfaces;
using Atlas.Template.Core.Models;
using Atlas.Template.Services.ExternalAuth;
using System.Threading;
using System.Threading.Tasks;

namespace Atlas.Template.UnitTests.ExternalAuth
{
    public class ExternalAuthProviderResolverTests
    {
        [Fact]
        public void Resolve_ReturnsRegisteredProvider_IgnoringCase()
        {
            var provider = new FakeExternalAuthProvider("Google");
            var resolver = new ExternalAuthProviderResolver(new[] { provider });

            var resolved = resolver.Resolve("google");

            Assert.Same(provider, resolved);
        }

        [Fact]
        public void Resolve_ThrowsBadRequest_WhenProviderIsUnknown()
        {
            var resolver = new ExternalAuthProviderResolver(new[] { new FakeExternalAuthProvider("Google") });

            Assert.Throws<BadRequestException>(() => resolver.Resolve("Twitter"));
        }

        [Fact]
        public void Resolve_ThrowsBadRequest_WhenProviderIsDisabled()
        {
            var resolver = new ExternalAuthProviderResolver(new[] { new FakeExternalAuthProvider("Google", isEnabled: false) });

            Assert.Throws<BadRequestException>(() => resolver.Resolve("Google"));
        }

        [Fact]
        public void GetEnabledProviders_ReturnsOnlyEnabledProviders()
        {
            var enabled = new FakeExternalAuthProvider("Google");
            var disabled = new FakeExternalAuthProvider("Facebook", isEnabled: false);
            var resolver = new ExternalAuthProviderResolver(new[] { enabled, disabled });

            var providers = resolver.GetEnabledProviders();

            var single = Assert.Single(providers);
            Assert.Equal("Google", single.Name);
        }

        private sealed class FakeExternalAuthProvider : IExternalAuthProvider
        {
            public FakeExternalAuthProvider(string name, bool isEnabled = true)
            {
                Name = name;
                IsEnabled = isEnabled;
            }

            public string Name { get; }

            public bool IsEnabled { get; }

            public Task<ExternalUserInfo> ValidateAsync(ExternalLoginDto dto, CancellationToken cancellationToken = default)
                => Task.FromResult(new ExternalUserInfo { Provider = Name, ProviderKey = "key" });
        }
    }
}
