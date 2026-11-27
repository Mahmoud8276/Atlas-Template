using Atlas.Template.Core.Enums;
using System;

namespace Atlas.Template.Core.Options
{
    /// <summary>
    /// All configured database providers plus the one the application is currently using.
    /// Only the active provider's connection string and migrations assembly are used at runtime.
    /// </summary>
    public class DatabaseOptions
    {
        public DatabaseProvider Provider { get; set; }

        public DatabaseProviderOptions SqlServer { get; set; } = new DatabaseProviderOptions();

        public DatabaseProviderOptions PostgreSql { get; set; } = new DatabaseProviderOptions();

        public DatabaseProviderOptions GetActive()
            => Provider switch
            {
                DatabaseProvider.SqlServer => SqlServer,
                DatabaseProvider.PostgreSql => PostgreSql,
                _ => throw new InvalidOperationException($"Unsupported database provider '{Provider}'.")
            };
    }

    public class DatabaseProviderOptions
    {
        public string ConnectionString { get; set; } = string.Empty;

        /// <summary>
        /// Simple name of the assembly containing this provider's EF Core migrations.
        /// </summary>
        public string MigrationsAssembly { get; set; } = string.Empty;
    }
}
