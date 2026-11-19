namespace Atlas.Template.Core.Options
{
    /// <summary>
    /// Configuration for the Facebook external login provider, bound from the
    /// "Authentication:Facebook" section.
    /// </summary>
    public class FacebookAuthOptions
    {
        public bool Enabled { get; set; }

        /// <summary>The Facebook application id the access token must belong to.</summary>
        public string AppId { get; set; }

        /// <summary>
        /// The Facebook application secret, used to build the app access token that
        /// verifies a user token was issued for this application.
        /// </summary>
        public string AppSecret { get; set; }
    }
}
