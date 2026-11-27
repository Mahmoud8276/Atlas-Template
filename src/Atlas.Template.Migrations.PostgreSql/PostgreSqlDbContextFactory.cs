using Atlas.Template.Infrastructure.DbContexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using System.Linq;

namespace Atlas.Template.Migrations.PostgreSql
{
    /// <summary>
    /// Pins the EF design-time model to PostgreSQL so migrations generated in this
    /// project cannot accidentally be scaffolded for a different provider.
    /// </summary>
    public sealed class PostgreSqlDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            // EF tools don't need a live connection to scaffold migrations.
            var connectionString = args.FirstOrDefault()
                ?? "Host=localhost;Database=atlas;Username=postgres;Password=postgres";

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(connectionString, postgres => postgres.MigrationsAssembly(
                    typeof(PostgreSqlDbContextFactory).Assembly.GetName().Name!))
                .Options;

            return new AppDbContext(options);
        }
    }
}
