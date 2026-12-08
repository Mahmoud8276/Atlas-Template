<div align="center">

  <img src="assets/atlas-logo.png" alt="Atlas Template" width="280"/>

  <h3>A reusable ASP.NET Core Web API starter template</h3>

  <p>
    Build on a solid architecture instead of rebuilding backend infrastructure from scratch.
  </p>

  <p>
    <img src="https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 8"/>
    <img src="https://img.shields.io/badge/ASP.NET_Core-8.0-512BD4?logo=dotnet&logoColor=white" alt="ASP.NET Core 8"/>
    <img src="https://img.shields.io/badge/SQL_Server-CC2927?logo=microsoftsqlserver&logoColor=white" alt="SQL Server"/>
    <img src="https://img.shields.io/badge/PostgreSQL-4169E1?logo=postgresql&logoColor=white" alt="PostgreSQL"/>
    <img src="https://img.shields.io/github/license/Mahmoud8276/Atlas-Template" alt="License"/>
  </p>

</div>

---

Atlas is a reusable ASP.NET Core Web API starter template built on Clean Architecture. It exists so that starting a new backend project doesn't mean re-solving the same setup problems every time — authentication, data access patterns, error handling, validation, and API conventions are already in place and ready to build on top of.

Instead of wiring up Identity, JWT, a repository pattern, and consistent error responses from scratch on day one of every new project, you clone Atlas, rename it, and start writing the business logic that's actually specific to your product.

## Who this is for

You're a .NET developer starting a new Web API project and want a solid, opinionated Clean Architecture foundation — generic data access, authentication, and error handling already solved — so you can spend your first day on business logic instead of plumbing.

## Tech stack

| Concern | Library |
|---|---|
| Framework | ASP.NET Core 8 (.NET 8) |
| Data access | Entity Framework Core 8 (SQL Server or PostgreSQL, selected at startup) |
| File storage | Local filesystem or any S3-compatible service (Backblaze B2, IDrive e2, AWS S3, MinIO, Cloudflare R2) |
| Identity & auth | ASP.NET Core Identity, JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`) |
| External login | Google.Apis.Auth (Google id_token), Facebook Graph API |
| Validation | FluentValidation |
| Object mapping | Mapster |
| Email | MailKit / MimeKit |
| API docs | Swashbuckle (Swagger) |
| API versioning | Asp.Versioning.Mvc |

## Architecture

Atlas follows Clean Architecture across its four main projects, each depending only on the layers beneath it. Two additional projects hold provider-specific EF Core migrations:

![Architecture layers](assets/01-architecture-layers.svg)

- **`Atlas.Template.Core`** — the innermost layer. Domain models, interfaces, DTOs, FluentValidation validators, custom exceptions, options, and enums. No project references — everything else depends on this, it depends on nothing.
- **`Atlas.Template.Infrastructure`** — EF Core concerns: `AppDbContext`, the generic repository, `UnitOfWork`, entity configurations, and data seeders. Knows nothing about HTTP, business rules, or which database provider is active.
- **`Atlas.Template.Services`** — the business layer. Generic Read/Write service base classes, concrete services (account, user, token, email), mapping, and all the `IServiceCollection` wiring that `Program.cs` calls into. This is where the active provider and the validators from Core are registered.
- **`Atlas.Template.Api`** — the composition root. Thin controllers, the global exception handler, Swagger/versioning setup, and `Program.cs`. It references the migration projects so migrations can be found at runtime.
- **`Atlas.Template.Migrations.SqlServer`** / **`Atlas.Template.Migrations.PostgreSql`** — one migrations set per provider, each with its own design-time factory. They depend only on Infrastructure and never the other way around.

See [`docs/01-architecture.md`](docs/01-architecture.md) for the full breakdown of why the layers are shaped this way.

## Project structure

```
Atlas-template/
├── src/
│   ├── Atlas.Template.Api/                  # Controllers, Program.cs, exception handler, Swagger
│   ├── Atlas.Template.Core/                 # Models, interfaces, DTOs, validators, exceptions, options
│   ├── Atlas.Template.Infrastructure/       # DbContext, repositories, entity configs, data seeders
│   ├── Atlas.Template.Services/             # Business services, DI wiring, mapping
│   ├── Atlas.Template.Migrations.SqlServer/ # SQL Server migrations + design-time factory
│   └── Atlas.Template.Migrations.PostgreSql/# PostgreSQL migrations + design-time factory
├── docs/                                    # Tutorial-style documentation
├── assets/
└── test/
```

## Features

### Implemented

- **Clean Architecture layering** 
- **ASP.NET Core Identity** 
- **JWT authentication** with refresh token rotation and explicit revocation (cookie-based refresh token delivery)
- **External login** — client-side token exchange for Google and Facebook, extensible to any provider via `IExternalAuthProvider` (auto-discovered, no schema change)
- **Generic repository + Unit of Work pattern**
- **Specification pattern** for filtering, ordering, includes, and pagination without leaking query logic into services
- **Generic Read/Write service pattern** 
- **FluentValidation** request validators in Core, surfaced as `ValidationProblemDetails`
- **Unified error handling**
- **API versioning** 
- **Consistent response envelope** (`Response` / `Response<T>`) for handled outcomes (validation failures use `ValidationProblemDetails`)
- **Data seeders** with automatic discovery via reflection and explicit run ordering
- **Custom email system** — layout-wrapped HTML templates sent via MailKit
- **Multi-vendor file storage** — local filesystem or any S3-compatible vendor (Backblaze B2, IDrive e2, AWS S3, MinIO, R2), with vendor and visibility chosen explicitly in code; private S3 objects use presigned URLs and private local files use signed, expiring download links
- **Fully implemented account flow** — register, login, confirm email, forget/reset password, refresh/revoke token, get/update/delete own profile, change password
- **Multiple database providers** — SQL Server or PostgreSQL selected through strongly typed configuration, with a separate migrations project per provider
- **Options pattern** for typed configuration (e.g. `EmailOptions`, `DatabaseOptions`)



# Getting Started


## 1. Clone the repository

Create or navigate to your projects directory, then clone the repository:

```bash
git clone https://github.com/Mahmoud8276/Atlas-Template.git
cd Atlas-Template

```

Open `Atlas.Template.sln` in Visual Studio or your preferred editor.

## 2. Rename the Template

Rename the Atlas template for your new project using the `Rename-AtlasTemplate.ps1` PowerShell script. The script iterates through the project and renames the essential parts of the template to match your new project name.

Open PowerShell and run the following command from the root directory of the Atlas template:

```powershell
.\Rename-AtlasTemplate.ps1 -NewName "NewProjectName"
```

If PowerShell's Execution Policy prevents the script from running, use:

```powershell
powershell -ExecutionPolicy Bypass -File .\Rename-AtlasTemplate.ps1 -NewName "NewProjectName"
```

> **Note:** Replace `NewProjectName` with the actual name of your project.


## 3. Configure the application

Atlas Template uses the standard ASP.NET Core configuration system. Configure the following values in `appsettings.Development.json` or, preferably, provide sensitive values through **.NET User Secrets** or environment variables.

```jsonc
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",        // Default application log level
      "Microsoft.AspNetCore": "Warning" // ASP.NET Core framework log level
    }
  },

  "AllowedHosts": "*", // Hosts allowed to access the application

  "Database": {
    "Provider": "SqlServer", // SqlServer or PostgreSql
    "SqlServer": {
      "ConnectionString": "", // SQL Server connection string
      "MigrationsAssembly": "Atlas.Template.Migrations.SqlServer"
    },
    "PostgreSql": {
      "ConnectionString": "", // PostgreSQL connection string
      "MigrationsAssembly": "Atlas.Template.Migrations.PostgreSql"
    }
  },

  "Storage": {
    "BaseUrl": "", // Application base URL, used for local file URLs and email links
    "UrlSigningKey": "", // Long random HMAC key for private local download links
    "Vendors": {
      "Local": {
        "Provider": "Local",
        "Public": {
          "RootPath": "wwwroot/files", // Must be inside wwwroot so it is served statically
          "RequestPath": "/files"
        },
        "Private": {
          "RootPath": "storage/private" // Must stay outside wwwroot
        }
      }
    }
  },

  "Jwt": {
    "Key": "", // Secret key used to sign JWT access tokens
    "Issuer": "", // Identifies the application that issues the token
    "Audience": "", // Identifies the intended recipient of the token
    "ExpirationInMinutes": 30, // Access token lifetime
    "RefreshTokenExpirationInDays": 30 // Refresh token lifetime
  },

  "Email": {
    "Host": "", // SMTP server used to send emails
    "SenderEmail": "", // Email address used as the sender
    "SenderName": "Atlas Template", // Display name shown to recipients
    "Password": "", // SMTP password or provider-specific app password
    "Port": 587 // SMTP port
  },

  "Authentication": {
    "Google": {
      "Enabled": false, // Enable Google Sign-In
      "ClientId": "" // OAuth client id the Google id_token is issued for
    },
    "Facebook": {
      "Enabled": false, // Enable Facebook Login
      "AppId": "", // Facebook application id
      "AppSecret": "" // Facebook application secret
    }
  }
}

```

> **Tip:** Do not commit real passwords, connection strings, or JWT keys. Use [User Secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets) for local development.

## 4. Create and apply migrations

Migrations live in one project per provider. Use that project as both `--project` and `--startup-project` so its design-time factory pins the correct provider:

```bash
# SQL Server
dotnet ef migrations add AddProduct --project src\Atlas.Template.Migrations.SqlServer --startup-project src\Atlas.Template.Migrations.SqlServer

# PostgreSQL
dotnet ef migrations add AddProduct --project src\Atlas.Template.Migrations.PostgreSql --startup-project src\Atlas.Template.Migrations.PostgreSql
```

Set `Database:Provider` to `SqlServer` or `PostgreSql` and fill in that provider's connection string. The API applies the active provider's migrations automatically at startup. See [13 — Database Providers](docs/13-database-providers.md) for details.

## 5. Run the API

Restore dependencies and start the API:

```bash
dotnet restore
dotnet run --project src/Atlas.Template.Api

```

Entity Framework Core migrations are applied automatically during startup, and the database is seeded with the required initial data.

## 6. Explore the API

Once the API is running, open Swagger:

```text
https://localhost:<port>/swagger

```

## Documentation

Each file in `docs/` covers one part of the template in a tutorial style — a short explanation of *why* it's built that way, followed by a worked example. Read them in order the first time; use them as reference afterward.

| # | Doc | Covers |
|---|---|---|
| 01 | [Architecture](docs/01-architecture.md) | The four-project layering and why the dependency rule matters |
| 02 | [Generic Repository & Unit of Work](docs/02-generic-repository-and-uow.md) | Data access without writing a repository per entity |
| 03 | [Specifications](docs/03-specifications.md) | Filtering, ordering, includes, and pagination via the specification pattern |
| 04 | [Read/Write Service Pattern](docs/04-read-write-service-pattern.md) | Building a service on top of `ReadService`/`WriteService` |
| 05 | [Authentication & JWT](docs/05-authentication-and-jwt.md) | Identity setup, token issuing, refresh rotation, revocation |
| 06 | [Account & User Endpoints](docs/06-account-and-user-endpoints.md) | Walkthrough of the implemented account and user flows |
| 07 | [Exception Handling](docs/07-exception-handling.md) | The `AppException` hierarchy and the unified `ProblemDetails` response |
| 08 | [Email System](docs/08-email-system.md) | The layout-wrapped email templates and how to add a new one |
| 09 | [Data Seeding](docs/09-data-seeding.md) | Writing a new seeder and how ordering/auto-discovery works |
| 10 | [API Versioning & Responses](docs/10-api-versioning-and-responses.md) | Version routing, Swagger setup, the `Response<T>` envelope |
| 11 | [Configuration & Options](docs/11-configuration-and-options.md) | Required settings and the options pattern |
| 12 | [External Login](docs/12-external-login.md) | Google/Facebook sign-in via client-side token exchange, and adding your own provider |
| 13 | [Database Providers](docs/13-database-providers.md) | Selecting SQL Server or PostgreSQL, provider-specific migrations, and adding a provider |
| 14 | [Validation](docs/14-validation.md) | FluentValidation validators in Core, the global filter, and `ValidationProblemDetails` |
| 15 | [File Storage](docs/15-file-storage.md) | Local and S3-compatible vendors, public/private destinations, and signed private downloads |
