using Atlas.Template.Core.Interfaces;
using System.Collections.Generic;

namespace Atlas.Template.Services.IServices
{
    /// <summary>
    /// Resolves the <see cref="IExternalAuthProvider"/> registered for a provider
    /// name and exposes the currently enabled providers.
    /// </summary>
    public interface IExternalAuthProviderResolver
    {
        /// <summary>
        /// Returns the enabled provider registered under <paramref name="provider"/>.
        /// Throws when the provider is unknown or disabled.
        /// </summary>
        IExternalAuthProvider Resolve(string provider);

        /// <summary>The providers that are currently enabled through configuration.</summary>
        IReadOnlyList<IExternalAuthProvider> GetEnabledProviders();
    }
}
