# 13 — Database Providers

Atlas uses one `AppDbContext` and one set of entity configurations for every supported database. Entity Framework Core is the abstraction: the only provider-specific code is a `Use*` call at the composition root and the SQL that EF generates for each provider's migration set.

Two providers are supported today: **SQL Server** and **PostgreSQL**. SQLite is intentionally deferred — the same shape can be extended to it later.

## Why the provider is a configuration choice

Switching providers is a **startup/deployment decision**, not something that happens per request. The active provider is read from configuration when the service container is built:

```json
{
  "Database": {
    "Provider": "SqlServer",
    "SqlServer": {
      "ConnectionString": "Server=localhost;Database=AtlasTemplate;Trusted_Connection=True;TrustServerCertificate=True;",
      "MigrationsAssembly": "Atlas.Template.Migrations.SqlServer"
    },
    "PostgreSql": {
      "ConnectionString": "Host=localhost;Database=atlas;Username=postgres;Password=postgres;",
      "MigrationsAssembly": "Atlas.Template.Migrations.PostgreSql"
    }
  }
}
```

`DatabaseOptions` binds that section, and `GetActive()` returns the nested settings for the selected provider. `DatabaseOptionsValidator` runs via `ValidateOnStart()` and rejects an unknown provider, a blank active connection string or migrations assembly, or an assembly that cannot be loaded. Settings for the inactive provider are ignored, so you can keep both connection strings in the same file.

Use environment variables for deployment, for example:

```text
Database__Provider=PostgreSql
Database__PostgreSql__ConnectionString=Host=db;Database=atlas;Username=atlas;Password=...
```

## How registration works

All provider selection lives in `Services/ApplicatoinServicesConfig/ApplicationDbContext.cs`:

```csharp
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
    }
});
```

`AddOptionsConfigurations(config)` runs before this registration so the options are available. Everything above the composition root — controllers, services, repositories, and seeders — continues to depend only on `AppDbContext` and never on a provider package.

At startup, the existing migration hook applies only the active provider's migrations:

```csharp
if (context.Database.IsRelational())
    await context.Database.MigrateAsync();
```

`IsRelational()` keeps integration tests on EF's in-memory provider from trying to migrate.

## One migration project per provider

The same model produces different SQL on different providers (`nvarchar` vs `text`, `datetime2` vs `timestamp`, and so on). Keeping one migration set per provider avoids a single snapshot trying to serve two databases:

```text
src/
├── Atlas.Template.Migrations.SqlServer/
│   ├── SqlServerDbContextFactory.cs
│   └── Migrations/
└── Atlas.Template.Migrations.PostgreSql/
    ├── PostgreSqlDbContextFactory.cs
    └── Migrations/
```

Each project references Infrastructure and its own EF Core provider package. Infrastructure references neither migration project — that would be a cycle. The API references both so migrations are discoverable at runtime; Services never loads them.

Each design-time factory pins the model to its provider:

```csharp
public AppDbContext CreateDbContext(string[] args)
{
    var connectionString = args.FirstOrDefault() ?? "Server=(localdb)\\mssqllocaldb;...";

    var options = new DbContextOptionsBuilder<AppDbContext>()
        .UseSqlServer(connectionString,
            sql => sql.MigrationsAssembly(typeof(SqlServerDbContextFactory).Assembly.GetName().Name!))
        .Options;

    return new AppDbContext(options);
}
```

EF tools need a connection string to build the options, but they do not connect to the database when scaffolding migrations.

### Generating migrations

Pass the migration project as **both** the target and startup project:

```bash
# SQL Server
dotnet ef migrations add AddProduct \
  --project src/Atlas.Template.Migrations.SqlServer \
  --startup-project src/Atlas.Template.Migrations.SqlServer

# PostgreSQL
dotnet ef migrations add AddProduct \
  --project src/Atlas.Template.Migrations.PostgreSql \
  --startup-project src/Atlas.Template.Migrations.PostgreSql
```

Generate the migration in **every** provider project even when the model change is logically the same. Review the generated SQL for each provider before committing.

The template's `.gitignore` excludes migration files in these folders by default. Remove the corresponding ignore line if you want migrations tracked in your own project.

## Keeping the model portable

A few rules keep one model usable across providers:

* Avoid provider-specific SQL in entity configurations. `RegistrationTimestamp` is set to `DateTime.UtcNow` by `AppUser` instead of relying on SQL Server's `SYSUTCDATETIME()` default.
* Match logins on Identity's `NormalizedEmail`, not the raw `Email`. PostgreSQL string comparisons are case-sensitive by default, while SQL Server's common collations are not; using the normalized column makes behaviour consistent.
* Use the generic repository and EF abstractions rather than provider-specific SQL, unless you deliberately add a provider-specific implementation.

Unit tests build the model under both providers and assert there is no provider-specific default SQL, and resolve `AppDbContext` under each provider to verify the expected `Database.ProviderName`.

## Adding another provider

1. Add a value to `DatabaseProvider`, a nested `DatabaseProviderOptions` property, and a case in `GetActive()`.
2. Add a migration project referencing Infrastructure and that provider's EF Core package, plus an `IDesignTimeDbContextFactory<AppDbContext>` pinned to it.
3. Add the `Use*` call in `ApplicationDbContext.cs` and a config section with its connection string and migrations assembly name.
4. Add a `ProjectReference` from the API so migrations are available at runtime.
5. Add validation coverage and a model/registration test for the new provider.

Switching an existing deployment to a new provider still requires migrating that database first — the template never copies data between providers.

---

**Next:** back to [README](../README.md) or return to [11 — Configuration & Options](11-configuration-and-options.md).
