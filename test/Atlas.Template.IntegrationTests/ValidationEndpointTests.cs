using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace Atlas.Template.IntegrationTests
{
    /// <summary>
    /// Verifies that the global <c>ValidationFilter</c> runs in the real request pipeline
    /// and returns a <see cref="Microsoft.AspNetCore.Mvc.ValidationProblemDetails"/> payload.
    /// </summary>
    public class ValidationEndpointTests
    {
        private const string LoginEndpoint = "/api/v1/account/login";
        private const string ExternalLoginEndpoint = "/api/v1/account/external-login";
        private const string ForgetPasswordEndpoint = "/api/v1/account/forget-password";
        private const string RegisterEndpoint = "/api/v1/account/register";

        [Fact]
        public async Task Login_InvalidPayload_ReturnsValidationProblemDetails()
        {
            using var factory = new IntegrationTestFactory();
            var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync(
                LoginEndpoint,
                new { email = string.Empty, password = string.Empty });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var errors = body.GetProperty("errors");

            Assert.Contains(
                "Email Is Required!",
                errors.GetProperty("Email").EnumerateArray().Select(error => error.GetString()));
            Assert.Contains(
                "Password Is Required!",
                errors.GetProperty("Password").EnumerateArray().Select(error => error.GetString()));

            Assert.Equal("One or more validation errors occurred.", body.GetProperty("title").GetString());
            Assert.False(string.IsNullOrWhiteSpace(body.GetProperty("traceId").GetString()));
            Assert.True(body.TryGetProperty("timestamp", out _));
        }

        [Fact]
        public async Task Login_ValidPayload_ContinuesToTheService()
        {
            using var factory = new IntegrationTestFactory();
            var client = factory.CreateClient();

            // The payload is valid, so the filter must let it through and the service
            // reports the missing account instead of a validation problem.
            var response = await client.PostAsJsonAsync(
                LoginEndpoint,
                new { email = "missing@example.com", password = "secret" });

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.False(body.GetProperty("isSuccess").GetBoolean());
        }

        [Fact]
        public async Task ExternalLogin_MissingTokens_ReturnsValidationProblemDetails()
        {
            using var factory = new IntegrationTestFactory();
            var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync(
                ExternalLoginEndpoint,
                new { provider = "Google" });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var errors = body.GetProperty("errors");

            Assert.Contains(
                "Either an id token or an access token is required.",
                errors.GetProperty("IdToken").EnumerateArray().Select(error => error.GetString()));
        }

        [Fact]
        public async Task ForgetPassword_InvalidPayload_ReturnsValidationProblemDetails()
        {
            using var factory = new IntegrationTestFactory();
            var client = factory.CreateClient();

            var response = await client.PostAsJsonAsync(
                ForgetPasswordEndpoint,
                new { email = "not-an-email", clientUrl = "not-a-url" });

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var errors = body.GetProperty("errors");

            Assert.Contains(
                "Invalid email address!",
                errors.GetProperty("Email").EnumerateArray().Select(error => error.GetString()));
            Assert.Contains(
                "Invalid URL!",
                errors.GetProperty("ClientUrl").EnumerateArray().Select(error => error.GetString()));
        }

        [Fact]
        public async Task Register_FormBoundInvalidPayload_ReturnsValidationProblemDetails()
        {
            using var factory = new IntegrationTestFactory();
            var client = factory.CreateClient();

            // Every field binds successfully, so [ApiController]'s implicit-required handling
            // does not short-circuit and the request reaches the FluentValidation filter.
            var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Email"] = "not-an-email",
                ["Password"] = "Password1!",
                ["PasswordConfirmation"] = "Different1!",
                ["FirstName"] = "Jane",
                ["LastName"] = "Doe",
                ["PhoneNumber"] = "abc"
            });

            var response = await client.PostAsync(RegisterEndpoint, form);

            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            var errors = body.GetProperty("errors");

            // Confirms the filter resolves the runtime argument type for [FromForm] actions too.
            Assert.Contains(
                "Password and Password Confirmation Does not Match!",
                errors.GetProperty("PasswordConfirmation").EnumerateArray().Select(error => error.GetString()));
            Assert.Contains(
                "Invalid phone number!",
                errors.GetProperty("PhoneNumber").EnumerateArray().Select(error => error.GetString()));
            Assert.True(errors.TryGetProperty("Email", out _));
        }
    }
}
