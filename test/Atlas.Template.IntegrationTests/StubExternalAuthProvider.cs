using Atlas.Template.Core.Dtos.AccountDtos;
using Atlas.Template.Core.Interfaces;
using Atlas.Template.Core.Models;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Atlas.Template.IntegrationTests
{
    /// <summary>
    /// Deterministic stand-in for a real provider so integration tests never call
    /// Google or Facebook. Each test configures <see cref="Result"/> and
    /// <see cref="ExceptionToThrow"/> as needed.
    /// </summary>
    public class StubExternalAuthProvider : IExternalAuthProvider
    {
        public const string ProviderName = "Google";

        public string Name => ProviderName;

        public bool IsEnabled { get; set; } = true;

        public ExternalUserInfo Result { get; set; } = new()
        {
            Provider = ProviderName,
            ProviderKey = "google-user-1",
            Email = "jane@example.com",
            EmailVerified = true,
            FirstName = "Jane",
            LastName = "Doe"
        };

        public Exception? ExceptionToThrow { get; set; }

        public Task<ExternalUserInfo> ValidateAsync(ExternalLoginDto dto, CancellationToken cancellationToken = default)
        {
            if (ExceptionToThrow is not null)
                throw ExceptionToThrow;

            return Task.FromResult(Result);
        }
    }
}
