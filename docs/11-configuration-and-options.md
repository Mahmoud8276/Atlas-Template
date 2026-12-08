# 11 — Configuration & Options

Every environment-specific value Atlas needs — connection strings, signing keys, SMTP credentials — flows through ASP.NET Core configuration, bound into strongly-typed options classes rather than pulled out with raw string lookups scattered through the codebase.

## The configuration shape

`appsettings.json` declares every section the app expects, with the values left blank for each environment to fill in:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "Database": {
    "Provider": "SqlServer",
    "SqlServer": {
      "ConnectionString": "",
      "MigrationsAssembly": "Atlas.Template.Migrations.SqlServer"
    },
    "PostgreSql": {
      "ConnectionString": "",
      "MigrationsAssembly": "Atlas.Template.Migrations.PostgreSql"
    }
  },
  "Storage": {
    "BaseUrl": "",
    "UrlSigningKey": "",
    "Vendors": {
      "Local": {
        "Provider": "Local",
        "Public": {
          "RootPath": "wwwroot/files",
          "RequestPath": "/files"
        },
        "Private": {
          "RootPath": "storage/private"
        }
      }
    }
  },
  "Jwt": {
    "Key": "",
    "Issuer": "",
    "Audience": "",
    "ExpirationInMinutes": 30,
    "RefreshTokenExpirationInDays": 30
  },
  "Email": {
    "Host": "",
    "SenderEmail": "",
    "SenderName": "Atlas Template",
    "Password": "",
    "Port": 587
  },
  "Authentication": {
    "Google": {
      "Enabled": false,
      "ClientId": ""
    },
    "Facebook": {
      "Enabled": false,
      "AppId": "",
      "AppSecret": ""
    }
  }
}
```

## What each value means, and where it comes from

| Property | Meaning | Where the value comes from |
|---|---|---|
| `Database:Provider` | Which provider is active: `SqlServer` or `PostgreSql`. | A deliberate deployment choice. Changing it is a redeploy, not a hot swap — see [13 — Database Providers](13-database-providers.md). |
| `Database:SqlServer:ConnectionString` / `Database:PostgreSql:ConnectionString` | Connection string for each provider. Only the active provider's value is used. | Your database instance's connection details — e.g. `Server=localhost;Database=AtlasTemplate;Trusted_Connection=True;TrustServerCertificate=True;` for local SQL Server, or `Host=localhost;Database=atlas;Username=postgres;Password=...` for PostgreSQL. |
| `Database:SqlServer:MigrationsAssembly` / `Database:PostgreSql:MigrationsAssembly` | Simple assembly name holding that provider's migrations. | The project names `Atlas.Template.Migrations.SqlServer` / `Atlas.Template.Migrations.PostgreSql`; EF loads the active one at startup. |
| `Jwt:Key` | The symmetric key used to sign access tokens. | Not looked up anywhere — you generate any sufficiently long, random string yourself. It just needs to stay consistent for as long as tokens signed with it should remain valid. |
| `Jwt:Issuer` / `Jwt:Audience` | Identify who issued the token and who it's intended for. | Conventionally your application's name or domain (e.g. `AtlasTemplate.Api`). They don't need to resolve to anything real — they just need to match between issuing and validating, which both happen inside this same app. |
| `Jwt:ExpirationInMinutes` / `Jwt:RefreshTokenExpirationInDays` | How long an access token and a refresh token stay valid, respectively. | A policy choice you set, not a value you look up — see [`docs/05-authentication-and-jwt.md`](05-authentication-and-jwt.md) for how each is used. |
| `Email:Host` / `Email:Port` | Your SMTP provider's server address and port. | Supplied by your SMTP provider — for Gmail, `smtp.gmail.com` on port `587`. |
| `Email:SenderEmail` / `Email:SenderName` | The address and display name mail is sent from. | The mailbox you're sending through, and whatever display name you want recipients to see. |
| `Email:Password` | Credential used to authenticate with the SMTP server. | For Gmail, an app password generated from your Google account — not your regular account password. See [`docs/08-email-system.md`](08-email-system.md) for how these are used to send mail. |
| `Storage:BaseUrl` | The base URL the running application is reachable at, used to build absolute links such as email confirmation URLs and uploaded image URLs, and to build local file URLs. | Locally, whatever `launchSettings.json` has the API listening on (e.g. `https://localhost:7001`); in a deployed environment, that environment's actual public URL. |
| `Storage:UrlSigningKey` | HMAC key used to sign short-lived private local download links. Required whenever a local private destination is configured. | Any long random secret — at least 32 characters. Rotating it invalidates every outstanding private local link. |
| `Storage:Vendors:<name>` | One storage vendor and its public and/or private destinations. `Provider` is `Local` or `S3`; S3 vendors add a shared `S3` connection section. | A deliberate choice made in configuration, then selected in code with `IStorageResolver.Get(...)`. See [`docs/15-file-storage.md`](15-file-storage.md). |
| `Authentication:Google:Enabled` / `ClientId` | Whether Google sign-in is offered, and the OAuth client id its `id_token`s are validated against. | The client id from your Google Cloud OAuth credentials. See [`docs/12-external-login.md`](12-external-login.md). |
| `Authentication:Facebook:Enabled` / `AppId` / `AppSecret` | Whether Facebook sign-in is offered, plus the app credentials used to verify an access token belongs to your app. | The app id and secret from your Facebook app's settings. See [`docs/12-external-login.md`](12-external-login.md). |

## Getting configuration into code: the options pattern

Rather than reaching into `IConfiguration` with a string key wherever a setting is needed, each section is bound once into its own class and handed out through dependency injection. `EmailOptions` is the pattern already in place, and it's the template for how every other section is wired the same way:

```csharp
public class EmailOptions
{
    public string Host { get; set; }
    public string SenderEmail { get; set; }
    public string SenderName { get; set; }
    public string Password { get; set; }
    public int Port { get; set; } = 587;
}
```

Binding happens once, in `Options.cs`:

```csharp
services.Configure<EmailOptions>(configuration.GetSection("Email"));
```

and from there, anything that needs it simply asks for `IOptions<EmailOptions>` in its constructor, the way `EmailService` does:

```csharp
public EmailService(IOptions<EmailOptions> emailOptions) => _emailOptions = emailOptions.Value;
```

The appeal of doing it this way rather than indexing into configuration directly is that a section's shape only exists in one place. A typo in a key name, or the wrong type for a value, surfaces at startup when the section is bound — not silently, the first time some deep call site happens to read a `null`. It also opens the door to `IOptionsSnapshot<T>` or `IOptionsMonitor<T>` later on, if configuration ever needs to reload without a full restart.

## Database options are validated at startup

`DatabaseOptions` follows the same pattern, but holds a provider selector plus one nested settings object per provider:

```csharp
public class DatabaseOptions
{
    public DatabaseProvider Provider { get; set; }
    public DatabaseProviderOptions SqlServer { get; set; } = new();
    public DatabaseProviderOptions PostgreSql { get; set; } = new();

    public DatabaseProviderOptions GetActive() => Provider switch
    {
        DatabaseProvider.SqlServer => SqlServer,
        DatabaseProvider.PostgreSql => PostgreSql,
        _ => throw new InvalidOperationException($"Unsupported database provider '{Provider}'.")
    };
}
```

`Options.cs` binds it with `ValidateOnStart()` and registers `DatabaseOptionsValidator`. A missing or blank active connection string, an undefined provider, or a migrations assembly that cannot be loaded therefore fails while the app is starting, not on the first request. Settings for the inactive provider are intentionally ignored.

`StorageOptions` is bound and validated the same way. `StorageOptionsValidator` checks every configured vendor and destination — that public local roots are inside `wwwroot`, private local roots are outside it and distinct, required signing keys and S3 buckets are present, and S3 credentials are either complete or absent. Storage configuration problems therefore stop startup instead of surfacing on the first upload. See [15 — File Storage](15-file-storage.md) for the full rules.

`ApplicationDbContext.cs` reads `IOptions<DatabaseOptions>.Value` at service registration time and calls `UseSqlServer` or `UseNpgsql` with the active provider's connection string and migrations assembly. No other layer needs to know which provider is in use.

**Next:** [12 — External Login](12-external-login.md) or [13 — Database Providers](13-database-providers.md).
