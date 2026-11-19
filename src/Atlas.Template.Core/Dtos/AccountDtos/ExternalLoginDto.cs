using System.ComponentModel.DataAnnotations;

namespace Atlas.Template.Core.Dtos.AccountDtos
{
    /// <summary>
    /// Payload sent by a client after it has completed the OAuth flow with an
    /// external provider on its own (SPA / mobile). The API never redirects; it
    /// only validates the token the client already holds.
    /// </summary>
    public class ExternalLoginDto
    {
        [Required(ErrorMessage = "Provider Is Required!")]
        public string Provider { get; set; }

        /// <summary>
        /// OIDC id_token issued by the provider (Google, Apple, ...). Validated
        /// against the provider's signing keys and your configured client id.
        /// </summary>
        public string? IdToken { get; set; }

        /// <summary>
        /// OAuth access token issued by the provider (Facebook, GitHub, ...).
        /// Validated by calling the provider's own API on the server side.
        /// </summary>
        public string? AccessToken { get; set; }
    }
}
