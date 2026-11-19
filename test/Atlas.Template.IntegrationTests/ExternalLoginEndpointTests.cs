using Atlas.Template.Core.Interfaces;
using Atlas.Template.Core.Models;
using Atlas.Template.Infrastructure.DbContexts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace Atlas.Template.IntegrationTests
{
    public class ExternalLoginEndpointTests
    {
        private const string Endpoint = "/api/v1/account/external-login";

        private static StubExternalAuthProvider StubOf(IntegrationTestFactory factory)
            => (StubExternalAuthProvider)factory.Services.GetRequiredService<IExternalAuthProvider>();

        private static Task<HttpResponseMessage> ExternalLoginAsync(HttpClient client, string provider = "Google")
            => client.PostAsJsonAsync(Endpoint, new { provider, idToken = "stub-token" });

        [Fact]
        public async Task ExternalLogin_CreatesUserAndIssuesTokens()
        {
            using var factory = new IntegrationTestFactory();
            var client = factory.CreateClient();

            var response = await ExternalLoginAsync(client);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            Assert.True(response.Headers.TryGetValues("Set-Cookie", out var cookies));
            Assert.Contains(cookies!, cookie => cookie.StartsWith("refreshToken="));

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.True(body.GetProperty("isSuccess").GetBoolean());
            Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("data").GetProperty("accessToken").GetString()));

            using var scope = factory.Services.CreateScope();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();

            var user = await userManager.FindByEmailAsync("jane@example.com");
            Assert.NotNull(user);
            Assert.True(user!.EmailConfirmed);
            Assert.Contains("User", await userManager.GetRolesAsync(user));
            Assert.NotNull(await userManager.FindByLoginAsync(StubExternalAuthProvider.ProviderName, "google-user-1"));
        }

        [Fact]
        public async Task ExternalLogin_SecondCall_ReusesTheSameUser()
        {
            using var factory = new IntegrationTestFactory();
            var client = factory.CreateClient();

            await ExternalLoginAsync(client);
            await ExternalLoginAsync(client);

            using var scope = factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            Assert.Equal(1, await db.Users.CountAsync(u => u.Email == "jane@example.com"));
        }

        [Fact]
        public async Task ExternalLogin_LinksExistingAccount_WhenProviderEmailIsVerified()
        {
            using var factory = new IntegrationTestFactory();
            var client = factory.CreateClient();

            string existingUserId;
            using (var scope = factory.Services.CreateScope())
            {
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                var existing = new AppUser
                {
                    UserName = "jane",
                    Email = "jane@example.com",
                    EmailConfirmed = true,
                    FirstName = "Jane",
                    LastName = "Doe"
                };

                var created = await userManager.CreateAsync(existing);
                Assert.True(created.Succeeded);
                existingUserId = existing.Id;
            }

            var response = await ExternalLoginAsync(client);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using (var scope = factory.Services.CreateScope())
            {
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                var linked = await userManager.FindByLoginAsync(StubExternalAuthProvider.ProviderName, "google-user-1");

                Assert.NotNull(linked);
                Assert.Equal(existingUserId, linked!.Id);

                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                Assert.Equal(1, await db.Users.CountAsync(u => u.Email == "jane@example.com"));
            }
        }

        [Fact]
        public async Task ExternalLogin_DoesNotLink_WhenProviderEmailIsNotVerified()
        {
            using var factory = new IntegrationTestFactory();
            StubOf(factory).Result = new ExternalUserInfo
            {
                Provider = StubExternalAuthProvider.ProviderName,
                ProviderKey = "google-user-2",
                Email = "jane@example.com",
                EmailVerified = false,
                FirstName = "Jane",
                LastName = "Doe"
            };
            var client = factory.CreateClient();

            using (var scope = factory.Services.CreateScope())
            {
                var userManager = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
                var existing = new AppUser
                {
                    UserName = "jane",
                    Email = "jane@example.com",
                    EmailConfirmed = true,
                    FirstName = "Jane",
                    LastName = "Doe"
                };
                Assert.True((await userManager.CreateAsync(existing)).Succeeded);
            }

            var response = await ExternalLoginAsync(client);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            using (var scope = factory.Services.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                // A second, separate account is created instead of hijacking the existing one.
                Assert.Equal(2, await db.Users.CountAsync(u => u.Email == "jane@example.com"));
            }
        }

        [Fact]
        public async Task ExternalLogin_UnknownProvider_ReturnsBadRequest()
        {
            using var factory = new IntegrationTestFactory();
            var client = factory.CreateClient();

            var response = await ExternalLoginAsync(client, provider: "Twitter");

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        [Fact]
        public async Task ExternalLogin_InvalidToken_ReturnsUnauthorized()
        {
            using var factory = new IntegrationTestFactory();
            StubOf(factory).ExceptionToThrow = new InvalidOperationException("token rejected");
            var client = factory.CreateClient();

            var response = await ExternalLoginAsync(client);

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.False(body.GetProperty("isSuccess").GetBoolean());
        }

        [Fact]
        public async Task GetProviders_ReturnsEnabledProviders()
        {
            using var factory = new IntegrationTestFactory();
            var client = factory.CreateClient();

            var response = await client.GetAsync($"{Endpoint}/providers");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var providers = body.GetProperty("data").EnumerateArray().Select(p => p.GetString()).ToList();

            Assert.Contains(StubExternalAuthProvider.ProviderName, providers);
        }
    }
}
