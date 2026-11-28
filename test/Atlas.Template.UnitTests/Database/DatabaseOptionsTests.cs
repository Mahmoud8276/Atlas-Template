using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Options;
using Atlas.Template.Services.ApplicatoinServicesConfig;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;

namespace Atlas.Template.UnitTests.Database
{
    public class DatabaseOptionsTests
    {
        [Fact]
        public void GetActive_ReturnsSqlServer_WhenSqlServerIsSelected()
        {
            var options = new DatabaseOptions { Provider = DatabaseProvider.SqlServer };

            Assert.Same(options.SqlServer, options.GetActive());
        }

        [Fact]
        public void GetActive_ReturnsPostgreSql_WhenPostgreSqlIsSelected()
        {
            var options = new DatabaseOptions { Provider = DatabaseProvider.PostgreSql };

            Assert.Same(options.PostgreSql, options.GetActive());
        }

        [Fact]
        public void GetActive_Throws_ForUnsupportedProvider()
        {
            var options = new DatabaseOptions { Provider = (DatabaseProvider)999 };

            Assert.Throws<InvalidOperationException>(() => options.GetActive());
        }

        [Fact]
        public void Bind_ReadsNestedProviderSections()
        {
            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Database:Provider"] = "PostgreSql",
                    ["Database:SqlServer:ConnectionString"] = "Server=local;Database=atlas;",
                    ["Database:SqlServer:MigrationsAssembly"] = "Atlas.Template.Migrations.SqlServer",
                    ["Database:PostgreSql:ConnectionString"] = "Host=localhost;Database=atlas;",
                    ["Database:PostgreSql:MigrationsAssembly"] = "Atlas.Template.Migrations.PostgreSql"
                })
                .Build();

            var options = configuration.GetSection("Database").Get<DatabaseOptions>()!;

            Assert.Equal(DatabaseProvider.PostgreSql, options.Provider);
            Assert.Equal("Server=local;Database=atlas;", options.SqlServer.ConnectionString);
            Assert.Equal("Atlas.Template.Migrations.SqlServer", options.SqlServer.MigrationsAssembly);
            Assert.Equal("Host=localhost;Database=atlas;", options.PostgreSql.ConnectionString);
            Assert.Equal("Atlas.Template.Migrations.PostgreSql", options.PostgreSql.MigrationsAssembly);
            Assert.Same(options.PostgreSql, options.GetActive());
        }

        [Fact]
        public void Validator_AcceptsValidActiveProvider()
        {
            var options = ValidOptions();

            var result = new DatabaseOptionsValidator().Validate(null, options);

            Assert.True(result.Succeeded);
        }

        [Fact]
        public void Validator_RejectsUndefinedProvider()
        {
            var options = ValidOptions();
            options.Provider = (DatabaseProvider)999;

            var result = new DatabaseOptionsValidator().Validate(null, options);

            Assert.True(result.Failed);
            Assert.Contains("not supported", string.Join(" ", result.Failures), StringComparison.OrdinalIgnoreCase);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Validator_RejectsBlankActiveConnectionString(string? connectionString)
        {
            var options = ValidOptions();
            options.SqlServer.ConnectionString = connectionString!;

            var result = new DatabaseOptionsValidator().Validate(null, options);

            Assert.True(result.Failed);
            Assert.Contains("ConnectionString", string.Join(" ", result.Failures), StringComparison.OrdinalIgnoreCase);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void Validator_RejectsBlankActiveMigrationsAssembly(string? migrationsAssembly)
        {
            var options = ValidOptions();
            options.SqlServer.MigrationsAssembly = migrationsAssembly!;

            var result = new DatabaseOptionsValidator().Validate(null, options);

            Assert.True(result.Failed);
            Assert.Contains("MigrationsAssembly", string.Join(" ", result.Failures), StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_RejectsUnloadableMigrationsAssembly()
        {
            var options = ValidOptions();
            options.SqlServer.MigrationsAssembly = "This.Assembly.Does.Not.Exist";

            var result = new DatabaseOptionsValidator().Validate(null, options);

            Assert.True(result.Failed);
            Assert.Contains("could not be loaded", string.Join(" ", result.Failures), StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public void Validator_IgnoresInactiveProviderSettings()
        {
            var options = ValidOptions();
            options.PostgreSql.ConnectionString = string.Empty;
            options.PostgreSql.MigrationsAssembly = string.Empty;

            var result = new DatabaseOptionsValidator().Validate(null, options);

            Assert.True(result.Succeeded);
        }

        private static DatabaseOptions ValidOptions()
            => new()
            {
                Provider = DatabaseProvider.SqlServer,
                SqlServer = new DatabaseProviderOptions
                {
                    ConnectionString = "Server=local;Database=atlas;",
                    MigrationsAssembly = typeof(DatabaseOptions).Assembly.GetName().Name!
                }
            };
    }
}
