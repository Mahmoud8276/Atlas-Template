using Atlas.Template.Core.Dtos.AccountDtos;
using Atlas.Template.Core.Exceptions;
using Atlas.Template.Core.Interfaces;
using Atlas.Template.Core.Models;
using Atlas.Template.Core.Options;
using Google.Apis.Auth;
using Microsoft.Extensions.Options;
using System.Threading;
using System.Threading.Tasks;

namespace Atlas.Template.Services.ExternalAuth
{
    /// <summary>
    /// Validates a Google id_token issued to the client (Google Sign-In) against
    /// Google's signing keys and the configured client id, then normalizes it into
    /// an <see cref="ExternalUserInfo"/>.
    /// </summary>
    public class GoogleExternalAuthProvider : IExternalAuthProvider
    {
        private readonly GoogleAuthOptions _options;

        public GoogleExternalAuthProvider(IOptions<GoogleAuthOptions> options)
        {
            _options = options.Value;
        }

        public string Name => "Google";

        public bool IsEnabled => _options.Enabled;

        public async Task<ExternalUserInfo> ValidateAsync(ExternalLoginDto dto, CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(dto.IdToken))
                throw new BadRequestException("A Google id token is required.");

            if (string.IsNullOrWhiteSpace(_options.ClientId))
                throw new BadRequestException(
                    "Google external login is not configured. Set 'Authentication:Google:ClientId'.");

            GoogleJsonWebSignature.Payload payload;
            try
            {
                payload = await GoogleJsonWebSignature.ValidateAsync(
                    dto.IdToken,
                    new GoogleJsonWebSignature.ValidationSettings
                    {
                        // Reject tokens minted for a different application.
                        Audience = new[] { _options.ClientId }
                    });
            }
            catch (InvalidJwtException ex)
            {
                throw new BadRequestException($"The Google id token is invalid: {ex.Message}");
            }

            return new ExternalUserInfo
            {
                Provider = Name,
                ProviderKey = payload.Subject,
                Email = payload.Email,
                EmailVerified = payload.EmailVerified,
                FirstName = payload.GivenName,
                LastName = payload.FamilyName,
                Picture = payload.Picture
            };
        }
    }
}
