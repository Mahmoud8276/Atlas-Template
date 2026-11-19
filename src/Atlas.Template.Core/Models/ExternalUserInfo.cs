namespace Atlas.Template.Core.Models
{
    /// <summary>
    /// Provider-agnostic representation of a user's identity as reported by an
    /// external identity provider once its token has been validated.
    /// Every <c>IExternalAuthProvider</c> implementation normalizes its provider
    /// specific payload into this shape, so the account layer never has to know
    /// which provider a user signed in with.
    /// </summary>
    public class ExternalUserInfo
    {
        /// <summary>The provider that produced this identity, e.g. "Google".</summary>
        public string Provider { get; set; }

        /// <summary>
        /// The provider's stable, unique identifier for the user (the OIDC
        /// <c>sub</c> claim, the Facebook user id, ...). This is what links an
        /// external identity to a local account.
        /// </summary>
        public string ProviderKey { get; set; }

        public string? Email { get; set; }

        /// <summary>
        /// Whether the provider vouches that it has verified the email address.
        /// Only trusted for automatic account linking.
        /// </summary>
        public bool EmailVerified { get; set; }

        public string? FirstName { get; set; }

        public string? LastName { get; set; }

        /// <summary>URL of the user's avatar at the provider, if any.</summary>
        public string? Picture { get; set; }
    }
}
