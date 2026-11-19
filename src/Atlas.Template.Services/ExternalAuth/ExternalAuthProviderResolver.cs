using Atlas.Template.Core.Exceptions;
using Atlas.Template.Core.Interfaces;
using Atlas.Template.Services.IServices;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Atlas.Template.Services.ExternalAuth
{
    /// <summary>
    /// Default resolver that indexes every registered <see cref="IExternalAuthProvider"/>
    /// by name (case-insensitive), so the account layer can look providers up from a
    /// request without knowing about any concrete implementation.
    /// </summary>
    public class ExternalAuthProviderResolver : IExternalAuthProviderResolver
    {
        private readonly Dictionary<string, IExternalAuthProvider> _providers;

        public ExternalAuthProviderResolver(IEnumerable<IExternalAuthProvider> providers)
        {
            _providers = providers.ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
        }

        public IExternalAuthProvider Resolve(string provider)
        {
            if (string.IsNullOrWhiteSpace(provider) || !_providers.TryGetValue(provider, out var resolved))
                throw new BadRequestException($"Unsupported external login provider '{provider}'.");

            if (!resolved.IsEnabled)
                throw new BadRequestException($"External login provider '{resolved.Name}' is not enabled.");

            return resolved;
        }

        public IReadOnlyList<IExternalAuthProvider> GetEnabledProviders()
            => _providers.Values.Where(p => p.IsEnabled).ToList();
    }
}
