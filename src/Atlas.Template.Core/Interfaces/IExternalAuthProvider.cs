using Atlas.Template.Core.Dtos.AccountDtos;
using Atlas.Template.Core.Models;
using System.Threading;
using System.Threading.Tasks;

namespace Atlas.Template.Core.Interfaces
{
    /// <summary>
    /// Validates a token issued by an external identity provider and returns a
    /// normalized <see cref="ExternalUserInfo"/>.
    /// <para>
    /// Implementations are discovered automatically by the provider resolver, so
    /// supporting a new provider ("and so on") is just a matter of dropping a new
    /// implementation into the Services layer and adding its configuration.
    /// </para>
    /// </summary>
    public interface IExternalAuthProvider
    {
        /// <summary>
        /// The provider name matched against the incoming request (case-insensitive),
        /// e.g. "Google" or "Facebook".
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Whether the provider is enabled through configuration. Disabled providers
        /// are rejected by the resolver and omitted from the provider listing.
        /// </summary>
        bool IsEnabled { get; }

        /// <summary>
        /// Validates the token carried by <paramref name="dto"/> against the provider
        /// and returns the normalized identity. Implementations should throw when the
        /// token is missing or invalid.
        /// </summary>
        Task<ExternalUserInfo> ValidateAsync(ExternalLoginDto dto, CancellationToken cancellationToken = default);
    }
}
