using Atlas.Template.Core.Interfaces;
using Atlas.Template.Infrastructure.DbContexts;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System;
using System.Collections.Generic;

namespace Atlas.Template.IntegrationTests
{
    /// <summary>
    /// Boots the real application (Program.cs and its full composition root) but swaps
    /// the configured relational database for a unique in-memory database and replaces the real
    /// external providers with <see cref="StubExternalAuthProvider"/>.
    /// </summary>
    public class IntegrationTestFactory : WebApplicationFactory<Program>
    {
        private readonly string _databaseName = $"atlas-tests-{Guid.NewGuid()}";

        public IntegrationTestFactory()
        {
            // Program.cs consumes configuration while it builds the service container,
            // which happens before ConfigureWebHost callbacks are applied. The values the
            // application needs at startup are therefore supplied through environment
            // variables, which are present before the entry point runs.
            var settings = new Dictionary<string, string>
            {
                ["ASPNETCORE_ENVIRONMENT"] = "Testing",
                ["Database__Provider"] = "SqlServer",
                ["Database__SqlServer__ConnectionString"] = "Server=(localdb)\\MSSQLLocalDB;Database=AtlasTests;Trusted_Connection=True;",
                ["Database__SqlServer__MigrationsAssembly"] = "Atlas.Template.Migrations.SqlServer",
                ["Storage__BaseUrl"] = "https://localhost",
                ["Storage__UrlSigningKey"] = "integration-test-url-signing-key-0123456789",
                ["Storage__Vendors__Local__Provider"] = "Local",
                ["Storage__Vendors__Local__Public__RootPath"] = "wwwroot/files",
                ["Storage__Vendors__Local__Public__RequestPath"] = "/files",
                ["Storage__Vendors__Local__Private__RootPath"] = "storage/private-tests",
                ["Storage__Vendors__Local__Private__UrlExpirationMinutes"] = "15",
                ["Jwt__Key"] = "integration-test-signing-key-that-is-long-enough-0123456789",
                ["Jwt__Issuer"] = "Atlas.Tests",
                ["Jwt__Audience"] = "Atlas.Tests",
                ["Jwt__ExpirationInMinutes"] = "30",
                ["Jwt__RefreshTokenExpirationInDays"] = "30",
                ["Authentication__Google__Enabled"] = "true",
                ["Authentication__Google__ClientId"] = "test-client-id"
            };

            foreach (var (key, value) in settings)
                Environment.SetEnvironmentVariable(key, value);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<DbContextOptions<AppDbContext>>();
                services.RemoveAll<AppDbContext>();
                services.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(_databaseName));

                services.RemoveAll<IExternalAuthProvider>();
                services.AddSingleton<IExternalAuthProvider, StubExternalAuthProvider>();
            });
        }
    }
}
