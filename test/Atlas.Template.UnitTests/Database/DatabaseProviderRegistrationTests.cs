using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Models;
using Atlas.Template.Core.Options;
using Atlas.Template.Infrastructure.DbContexts;
using Atlas.Template.Services.ApplicatoinServicesConfig;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Atlas.Template.UnitTests.Database
{
    public class DatabaseProviderRegistrationTests
    {
        [Theory]
        [InlineData(DatabaseProvider.SqlServer, "Microsoft.EntityFrameworkCore.SqlServer")]
        [InlineData(DatabaseProvider.PostgreSql, "Npgsql.EntityFrameworkCore.PostgreSQL")]
        public void AddApplicationDbContextConfigurations_RegistersSelectedProvider(
            DatabaseProvider provider,
            string expectedProviderName)
        {
            using var serviceProvider = BuildServices(provider);
            using var scope = serviceProvider.CreateScope();

            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            Assert.Equal(expectedProviderName, context.Database.ProviderName);
        }

        [Theory]
        [InlineData(DatabaseProvider.SqlServer)]
        [InlineData(DatabaseProvider.PostgreSql)]
        public void Model_HasNoProviderSpecificDefaultSql_ForRegistrationTimestamp(DatabaseProvider provider)
        {
            using var context = CreateContext(provider);

            var property = context.Model.FindEntityType(typeof(AppUser))!
                                  .FindProperty(nameof(AppUser.RegistrationTimestamp))!;

            Assert.Null(property.GetDefaultValueSql());
        }

        [Theory]
        [InlineData(DatabaseProvider.SqlServer)]
        [InlineData(DatabaseProvider.PostgreSql)]
        public void Model_ContainsApplicationEntities(DatabaseProvider provider)
        {
            using var context = CreateContext(provider);

            Assert.NotNull(context.Model.FindEntityType(typeof(AppUser)));
            Assert.NotNull(context.Model.FindEntityType(typeof(UserRole)));
            Assert.NotNull(context.Model.FindEntityType(typeof(RefreshToken)));
        }

        private static ServiceProvider BuildServices(DatabaseProvider provider)
        {
            var services = new ServiceCollection();
            services.AddOptions();
            services.Configure<DatabaseOptions>(options =>
            {
                options.Provider = provider;
                options.SqlServer = new DatabaseProviderOptions
                {
                    ConnectionString = "Server=local;Database=atlas;",
                    MigrationsAssembly = "Atlas.Template.Migrations.SqlServer"
                };
                options.PostgreSql = new DatabaseProviderOptions
                {
                    ConnectionString = "Host=localhost;Database=atlas;",
                    MigrationsAssembly = "Atlas.Template.Migrations.PostgreSql"
                };
            });
            services.AddApplicationDbContextConfigurations();

            return services.BuildServiceProvider();
        }

        private static AppDbContext CreateContext(DatabaseProvider provider)
        {
            var options = new DbContextOptionsBuilder<AppDbContext>();

            switch (provider)
            {
                case DatabaseProvider.SqlServer:
                    options.UseSqlServer("Server=local;Database=atlas;");
                    break;
                case DatabaseProvider.PostgreSql:
                    options.UseNpgsql("Host=localhost;Database=atlas;");
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(provider));
            }

            return new AppDbContext(options.Options);
        }
    }
}
