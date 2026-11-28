using Atlas.Template.Infrastructure.DbContexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using System.Linq;

namespace Atlas.Template.Migrations.SqlServer
{
    /// <summary>
    /// Pins the EF design-time model to SQL Server so migrations generated in this
    /// project cannot accidentally be scaffolded for a different provider.
    /// </summary>
    public sealed class SqlServerDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            // EF tools don't need a live connection to scaffold migrations.
            var connectionString = args.FirstOrDefault()
                ?? "Server=(localdb)\\mssqllocaldb;Database=AtlasTemplate;Trusted_Connection=True;TrustServerCertificate=True";

            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(connectionString, sql => sql.MigrationsAssembly(
                    typeof(SqlServerDbContextFactory).Assembly.GetName().Name!))
                .Options;

            return new AppDbContext(options);
        }
    }
}
