using Atlas.Template.Core.Dtos.AccountDtos;
using Atlas.Template.Core.Exceptions;
using Atlas.Template.Core.Options;
using Atlas.Template.Services.ExternalAuth;
using Microsoft.Extensions.Options;
using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Atlas.Template.UnitTests.ExternalAuth
{
    public class FacebookExternalAuthProviderTests
    {
        private static FacebookExternalAuthProvider CreateProvider(
            HttpMessageHandler handler,
            bool enabled = true,
            string appId = "app-id",
            string appSecret = "app-secret")
            => new(
                Options.Create(new FacebookAuthOptions { Enabled = enabled, AppId = appId, AppSecret = appSecret }),
                new StubHttpClientFactory(new HttpClient(handler)));

        [Fact]
        public void Name_IsFacebook()
        {
            var provider = CreateProvider(new StubHttpMessageHandler(_ => Json("{}")));

            Assert.Equal("Facebook", provider.Name);
        }

        [Fact]
        public async Task ValidateAsync_ThrowsBadRequest_WhenAccessTokenIsMissing()
        {
            var provider = CreateProvider(new StubHttpMessageHandler(_ => Json("{}")));

            await Assert.ThrowsAsync<BadRequestException>(
                () => provider.ValidateAsync(new ExternalLoginDto { Provider = "Facebook" }));
        }

        [Fact]
        public async Task ValidateAsync_ThrowsBadRequest_WhenNotConfigured()
        {
            var provider = CreateProvider(new StubHttpMessageHandler(_ => Json("{}")), appId: "", appSecret: "");

            await Assert.ThrowsAsync<BadRequestException>(
                () => provider.ValidateAsync(new ExternalLoginDto { Provider = "Facebook", AccessToken = "token" }));
        }

        [Fact]
        public async Task ValidateAsync_ThrowsBadRequest_WhenTokenIsNotValid()
        {
            var provider = CreateProvider(new StubHttpMessageHandler(_ => Json("{\"data\":{\"is_valid\":false}}")));

            await Assert.ThrowsAsync<BadRequestException>(
                () => provider.ValidateAsync(new ExternalLoginDto { Provider = "Facebook", AccessToken = "token" }));
        }

        [Fact]
        public async Task ValidateAsync_NormalizesProfile_WhenTokenIsValid()
        {
            var provider = CreateProvider(new StubHttpMessageHandler(request =>
                request.RequestUri!.AbsolutePath.EndsWith("debug_token")
                    ? Json("{\"data\":{\"is_valid\":true,\"app_id\":\"app-id\"}}")
                    : Json("{\"id\":\"42\",\"email\":\"jane@example.com\",\"first_name\":\"Jane\",\"last_name\":\"Doe\",\"picture\":{\"data\":{\"url\":\"https://img.example.com/jane.png\"}}}")));

            var result = await provider.ValidateAsync(
                new ExternalLoginDto { Provider = "Facebook", AccessToken = "token" });

            Assert.Equal("Facebook", result.Provider);
            Assert.Equal("42", result.ProviderKey);
            Assert.Equal("jane@example.com", result.Email);
            Assert.True(result.EmailVerified);
            Assert.Equal("Jane", result.FirstName);
            Assert.Equal("Doe", result.LastName);
            Assert.Equal("https://img.example.com/jane.png", result.Picture);
        }

        private static HttpResponseMessage Json(string json)
            => new(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };

        private sealed class StubHttpMessageHandler : HttpMessageHandler
        {
            private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;

            public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
                => _responder = responder;

            protected override Task<HttpResponseMessage> SendAsync(
                HttpRequestMessage request,
                CancellationToken cancellationToken)
                => Task.FromResult(_responder(request));
        }

        private sealed class StubHttpClientFactory : IHttpClientFactory
        {
            private readonly HttpClient _client;

            public StubHttpClientFactory(HttpClient client) => _client = client;

            public HttpClient CreateClient(string name) => _client;
        }
    }
}
