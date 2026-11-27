using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Options;
using Atlas.Template.Infrastructure.DbContexts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System;

namespace Atlas.Template.Services.ApplicatoinServicesConfig
{
    public static class ApplicationDbContext
    {
        public static IServiceCollection AddApplicationDbContextConfigurations(
            this IServiceCollection services)
        {
            // The active provider and its settings are resolved from the strongly typed
            // DatabaseOptions bound in AddOptionsConfigurations. All provider-specific
            // wiring lives here so the rest of the application stays provider-agnostic.
            services.AddDbContext<AppDbContext>((serviceProvider, options) =>
            {
                var database = serviceProvider.GetRequiredService<IOptions<DatabaseOptions>>().Value;
                var active = database.GetActive();

                switch (database.Provider)
                {
                    case DatabaseProvider.SqlServer:
                        options.UseSqlServer(active.ConnectionString,
                            sql => sql.MigrationsAssembly(active.MigrationsAssembly));
                        break;

                    case DatabaseProvider.PostgreSql:
                        options.UseNpgsql(active.ConnectionString,
                            postgres => postgres.MigrationsAssembly(active.MigrationsAssembly));
                        break;

                    default:
                        throw new InvalidOperationException(
                            $"Database provider '{database.Provider}' is not supported.");
                }
            });

            return services;
        }
    }
}
