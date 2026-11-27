using Atlas.Template.Core.Options;
using Microsoft.Extensions.Options;
using System;
using System.Reflection;

namespace Atlas.Template.Services.ApplicatoinServicesConfig
{
    /// <summary>
    /// Fails fast on a missing or incomplete configuration for the active database provider.
    /// </summary>
    public sealed class DatabaseOptionsValidator : IValidateOptions<DatabaseOptions>
    {
        public ValidateOptionsResult Validate(string? name, DatabaseOptions options)
        {
            if (options is null)
                return ValidateOptionsResult.Fail("The 'Database' configuration section is missing.");

            if (!Enum.IsDefined(options.Provider))
                return ValidateOptionsResult.Fail(
                    $"Database:Provider value '{options.Provider}' is not supported.");

            var active = options.GetActive();

            if (string.IsNullOrWhiteSpace(active.ConnectionString))
                return ValidateOptionsResult.Fail(
                    $"Database:{options.Provider}:ConnectionString is required.");

            if (string.IsNullOrWhiteSpace(active.MigrationsAssembly))
                return ValidateOptionsResult.Fail(
                    $"Database:{options.Provider}:MigrationsAssembly is required.");

            try
            {
                Assembly.Load(new AssemblyName(active.MigrationsAssembly));
            }
            catch (Exception ex)
            {
                return ValidateOptionsResult.Fail(
                    $"Database:{options.Provider}:MigrationsAssembly '{active.MigrationsAssembly}' could not be loaded: {ex.Message}");
            }

            return ValidateOptionsResult.Success;
        }
    }
}
