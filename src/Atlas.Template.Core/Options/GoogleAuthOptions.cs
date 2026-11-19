namespace Atlas.Template.Core.Options
{
    /// <summary>
    /// Configuration for the Google external login provider, bound from the
    /// "Authentication:Google" section.
    /// </summary>
    public class GoogleAuthOptions
    {
        public bool Enabled { get; set; }

        /// <summary>
        /// The OAuth client id the id_token was issued for. It is validated as the
        /// token's audience so tokens minted for another application are rejected.
        /// </summary>
        public string ClientId { get; set; }
    }
}
