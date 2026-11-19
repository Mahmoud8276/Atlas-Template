using Atlas.Template.Core.Dtos.AccountDtos;
using Atlas.Template.Core.Exceptions;
using Atlas.Template.Core.Interfaces;
using Atlas.Template.Core.Models;
using Atlas.Template.Core.Options;
using Microsoft.Extensions.Options;
using System;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Atlas.Template.Services.ExternalAuth
{
    /// <summary>
    /// Validates a Facebook access token (Facebook Login) by calling the Graph API
    /// on the server side: first confirming the token was issued for this app, then
    /// reading the profile.
    /// </summary>
    public class FacebookExternalAuthProvider : IExternalAuthProvider
    {
        private const string GraphApiBaseUrl = "https://graph.facebook.com/v21.0";

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private readonly FacebookAuthOptions _options;
        private readonly IHttpClientFactory _httpClientFactory;

        public FacebookExternalAuthProvider(IOptions<FacebookAuthOptions> options, IHttpClientFactory httpClientFactory)
        {
            _options = options.Value;
            _httpClientFactory = httpClientFactory;
        }

        public string Name => "Facebook";

        public bool IsEnabled => _options.Enabled;

        public async Task<ExternalUserInfo> ValidateAsync(ExternalLoginDto dto, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(dto.AccessToken))
                throw new BadRequestException("A Facebook access token is required.");

            if (string.IsNullOrWhiteSpace(_options.AppId) || string.IsNullOrWhiteSpace(_options.AppSecret))
                throw new BadRequestException(
                    "Facebook external login is not configured. Set 'Authentication:Facebook:AppId' and 'Authentication:Facebook:AppSecret'.");

            var httpClient = _httpClientFactory.CreateClient();
            var appAccessToken = $"{_options.AppId}|{_options.AppSecret}";

            await EnsureTokenBelongsToAppAsync(httpClient, dto.AccessToken, appAccessToken, cancellationToken);

            var profile = await GetProfileAsync(httpClient, dto.AccessToken, cancellationToken);

            return new ExternalUserInfo
            {
                Provider = Name,
                ProviderKey = profile.Id!,
                Email = profile.Email,
                // Facebook only returns an email it considers verified.
                EmailVerified = !string.IsNullOrEmpty(profile.Email),
                FirstName = profile.FirstName,
                LastName = profile.LastName,
                Picture = profile.Picture?.Data?.Url
            };
        }

        private static async Task EnsureTokenBelongsToAppAsync(
            HttpClient httpClient,
            string userAccessToken,
            string appAccessToken,
            CancellationToken cancellationToken)
        {
            var debugUrl = $"{GraphApiBaseUrl}/debug_token" +
                           $"?input_token={Uri.EscapeDataString(userAccessToken)}" +
                           $"&access_token={Uri.EscapeDataString(appAccessToken)}";

            using var response = await httpClient.GetAsync(debugUrl, cancellationToken);
            var content = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                throw new BadRequestException($"Facebook rejected the access token: {content}");

            var debug = JsonSerializer.Deserialize<FacebookDebugTokenResponse>(content, JsonOptions);
            if (debug?.Data is null || !debug.Data.IsValid)
                throw new BadRequestException("The Facebook access token is not valid.");
        }

        private static async Task<FacebookProfile> GetProfileAsync(
            HttpClient httpClient,
            string userAccessToken,
            CancellationToken cancellationToken)
        {
            var profileUrl = $"{GraphApiBaseUrl}/me" +
                             $"?fields=id,email,first_name,last_name,picture" +
                             $"&access_token={Uri.EscapeDataString(userAccessToken)}";

            using var response = await httpClient.GetAsync(profileUrl, cancellationToken);
            var content = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
                throw new BadRequestException($"Facebook rejected the access token: {content}");

            var profile = JsonSerializer.Deserialize<FacebookProfile>(content, JsonOptions);
            if (profile is null || string.IsNullOrEmpty(profile.Id))
                throw new BadRequestException("Facebook returned an empty profile.");

            return profile;
        }

        private sealed class FacebookDebugTokenResponse
        {
            public FacebookDebugTokenData? Data { get; set; }
        }

        private sealed class FacebookDebugTokenData
        {
            [JsonPropertyName("is_valid")] public bool IsValid { get; set; }

            [JsonPropertyName("app_id")] public string? AppId { get; set; }
        }

        private sealed class FacebookProfile
        {
            [JsonPropertyName("id")] public string? Id { get; set; }

            [JsonPropertyName("email")] public string? Email { get; set; }

            [JsonPropertyName("first_name")] public string? FirstName { get; set; }

            [JsonPropertyName("last_name")] public string? LastName { get; set; }

            [JsonPropertyName("picture")] public FacebookPicture? Picture { get; set; }
        }

        private sealed class FacebookPicture
        {
            [JsonPropertyName("data")] public FacebookPictureData? Data { get; set; }
        }

        private sealed class FacebookPictureData
        {
            [JsonPropertyName("url")] public string? Url { get; set; }
        }
    }
}
