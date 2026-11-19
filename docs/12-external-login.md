# 12 — External Login

Atlas ships with password-based login out of the box, but most modern clients also want "Sign in with Google" (and friends). This chapter covers the external login support: how a client hands the API a token it already obtained from a provider, how the API validates it, and how an external identity is turned into a local account — all without touching the database schema or the existing JWT machinery.

## The problem: two ways to do "Login with Google"

There are two broad ways to add external providers, and it's worth being explicit about which one this template implements.

**Option A — server-side OAuth redirect.** The API itself redirects the user to Google, receives the callback, and creates a cookie session. This is the classic MVC/ Razor Pages flow. It needs the browser to be redirected away from your SPA, which is awkward for a mobile app or a single-page front end.

**Option B — client-side token exchange.** The client (SPA, mobile app, desktop app) runs the provider's OAuth flow itself and ends up holding a token — a Google `id_token`, a Facebook `access_token`. It then POSTs that token to the API, which validates it server-side and issues the same JWT + refresh cookie pair the normal login endpoint does.

Atlas implements **option B**. It fits the token-based nature of the rest of the template, works identically for every kind of client, and — crucially — reuses the existing `TokenService`, `RefreshToken` entity, and refresh cookie delivery untouched. The API never redirects anyone.

## Why the schema doesn't change

ASP.NET Core Identity already has a table for exactly this: `AspNetUserLogins`, the same table `AddLoginAsync` writes to. It stores `(LoginProvider, ProviderKey, UserId)`. Atlas leans on it directly, so an external identity is just a normal Identity login row — no new entity, no migration, no change to `AppUser`.

That's the whole reason this feature is additive: an external user is an ordinary `AppUser` with one extra login row.

## The pieces

| Piece | Layer | Role |
|---|---|---|
| `IExternalAuthProvider` | Core | The abstraction: validate a provider token → normalized `ExternalUserInfo` |
| `ExternalUserInfo` | Core | Provider-agnostic identity (`Provider`, `ProviderKey`, `Email`, `EmailVerified`, names, picture) |
| `ExternalLoginDto` | Core | The request body: `Provider` + either `IdToken` or `AccessToken` |
| `GoogleExternalAuthProvider` | Services | Validates a Google `id_token` |
| `FacebookExternalAuthProvider` | Services | Validates a Facebook `access_token` via the Graph API |
| `IExternalAuthProviderResolver` | Services | Looks a provider up by name; lists the enabled ones |
| `AccountService.ExternalLoginAsync` | Services | The find/link/create logic and token issuance |

### `IExternalAuthProvider` — one interface, many providers

```csharp
public interface IExternalAuthProvider
{
    string Name { get; }
    bool IsEnabled { get; }
    Task<ExternalUserInfo> ValidateAsync(ExternalLoginDto dto, CancellationToken cancellationToken = default);
}
```

Each provider's only job is to turn a token into a normalized `ExternalUserInfo`. `ProviderKey` is the provider's *stable* identifier for the user — the OIDC `sub` claim for Google, the numeric user id for Facebook. That's the value the account layer stores in `AspNetUserLogins` and matches on later. `EmailVerified` is the flag that decides whether the email may be trusted for automatic account linking (more on that below).

### Provider names are strings, not an enum

`Name` is a plain string (`"Google"`, `"Facebook"`), matched case-insensitively. Adding a provider doesn't mean editing an enum and recompiling a switch statement — it means dropping in a new class.

## Adding a provider is just dropping in a class

Providers are discovered by reflection, exactly the way data seeders are (see [`docs/09-data-seeding.md`](09-data-seeding.md)). `CustomServices` scans the Services assembly for every non-abstract `IExternalAuthProvider` and registers it:

```csharp
var providerTypes = servicesAssembly
    .GetTypes()
    .Where(type => typeof(IExternalAuthProvider).IsAssignableFrom(type)
                   && !type.IsInterface
                   && !type.IsAbstract);

foreach (var providerType in providerTypes)
    services.AddScoped(typeof(IExternalAuthProvider), providerType);
```

So the recipe for a new provider — say GitHub — is:

1. Add a `GitHubAuthOptions` in Core and bind it in `Options.cs`.
2. Write `GitHubExternalAuthProvider : IExternalAuthProvider` in the Services layer.
3. Add an `Authentication:GitHub` section to configuration.

No registration code, no resolver changes. The resolver indexes every registered provider by `Name` at construction and is done.

## The endpoints

| Endpoint | What it does |
|---|---|
| `POST /api/v1/account/external-login` | Validates the provider token, finds/links/creates the local user, returns an access token and sets the refresh cookie |
| `GET /api/v1/account/external-login/providers` | Returns the names of the currently enabled providers |

The login endpoint returns the same `LoginDetailsDto` shape as `POST /login` — `User`, `AccessToken`, `RefreshToken`, `RefreshTokenExpiration` — with the refresh token delivered as the same HttpOnly cookie. From the client's point of view, after the token exchange everything is identical to a password login.

```jsonc
// POST /api/v1/account/external-login
{
  "provider": "Google",
  "idToken": "<the id_token the client got from Google>"
}
```

`idToken` is used by OIDC providers (Google, Apple); `accessToken` is used by providers you validate by calling their API (Facebook, GitHub). Only one is needed per provider.

## Validating a Google token

Google hands the client a signed JWT (the `id_token`). The provider validates its signature against Google's rotating public keys, checks expiry, and — importantly — checks the **audience** against your configured client id, so a token minted for a *different* application is rejected:

```csharp
payload = await GoogleJsonWebSignature.ValidateAsync(
    dto.IdToken,
    new GoogleJsonWebSignature.ValidationSettings
    {
        Audience = new[] { _options.ClientId }
    });
```

This is what the `Google.Apis.Auth` package provides. The validated payload then becomes the `ExternalUserInfo` (`Sub` → `ProviderKey`, `EmailVerified` → `EmailVerified`, and so on).

## Validating a Facebook token

Facebook doesn't use a JWT. The provider calls the Graph API server-side: first `/debug_token` to confirm the token is valid *and* was issued for this app (by comparing against an app access token built from your app id and secret), then `/me` to read the profile. Doing this on the server is what makes it trustworthy — a token is only accepted after Facebook itself confirms it.

## Turning an external identity into a local account

`AccountService.ExternalLoginAsync` delegates to `FindOrCreateExternalUserAsync`, which tries three things in order:

1. **Already linked?** `FindByLoginAsync(provider, providerKey)` — if this external identity already maps to a local user, log them in. (This is the second-login-and-onward path.)
2. **Email already has an account?** If the provider *verified* the email and a local account owns that address, link the external login to the existing account.
3. **Otherwise, create a new account** and link the external login to it.

### The one rule that matters: never trust an unverified email

Step 2 only runs when `externalUser.EmailVerified` is true:

```csharp
if (externalUser.EmailVerified && !string.IsNullOrWhiteSpace(externalUser.Email))
{
    var existingUser = await _userManager.FindByEmailAsync(externalUser.Email);
    if (existingUser is not null)
    {
        await LinkExternalLoginAsync(existingUser, externalUser);
        ...
    }
}
```

This is a security boundary, not a nicety. If a provider let a user set an arbitrary email without proving they own it, auto-linking on that email would let an attacker attach *their* external identity to *your* existing account. So linking requires the provider to vouch for the address. If it doesn't, step 3 creates a separate account instead — no hijacking.

### New external users

A newly created external user gets:

- `EmailConfirmed = true` — the provider already owns and verified the address; there's nothing left for Atlas to confirm.
- The default `User` role, same as a normal registration.
- A unique `UserName` derived from the email's local part (or the provider key), with a numeric suffix if it collides.
- An `AspNetUserLogins` row linking the provider identity.

If role assignment or login linking fails partway through, the just-created user is deleted so a half-created account is never left behind.

## Reusing the login result

Password login and external login both finish the same way — via `BuildLoginResultAsync`:

```csharp
private async Task<LoginDetailsDto> BuildLoginResultAsync(AppUser user)
{
    // reuse an active refresh token or mint a new one
    // map to UserDetailsDto, attach roles
    // issue the access token
}
```

Both `LoginUserAsync` and `ExternalLoginAsync` call it, so refresh-token reuse/rotation, role claims, and the `LoginDetailsDto` shape are guaranteed to stay in lockstep. An external login is, at the end, just a login.

## Error handling

Token validation failures are caught in `ExternalLoginAsync` and mapped to the standard response envelope rather than bubbling up as 500s:

- A provider throwing an `AppException` (e.g. a missing/invalid token) → that exception's status code and message.
- Any other exception from the provider → a generic `401` with "Invalid external authentication token." — provider internals aren't leaked to the client.
- An **unknown or disabled** provider → the resolver throws `BadRequestException` → `400` ProblemDetails, consistent with the rest of the API (see [`docs/07-exception-handling.md`](07-exception-handling.md)).

## Configuration

Two sections, both disabled by default, live under `Authentication`:

```jsonc
"Authentication": {
  "Google": {
    "Enabled": false,  // Enable Google Sign-In
    "ClientId": ""     // OAuth client id the Google id_token is issued for
  },
  "Facebook": {
    "Enabled": false,  // Enable Facebook Login
    "AppId": "",       // Facebook application id
    "AppSecret": ""    // Facebook application secret
  }
}
```

A provider only appears in `GET /external-login/providers` and is only resolvable once `Enabled` is `true`. The options are bound the same way every other section is — see [`docs/11-configuration-and-options.md`](11-configuration-and-options.md).

## Testing

The feature ships with two test projects (added to `Altas.Template.sln`):

- **`test/Atlas.Template.UnitTests`** — provider and resolver behaviour with no HTTP: the resolver's name matching/enabled filtering, and each provider's normalization and error cases. The Facebook tests inject a stubbed `IHttpClientFactory` so no network call is made.
- **`test/Atlas.Template.IntegrationTests`** — the real application booted via `WebApplicationFactory<Program>`, with the SQL Server database swapped for an EF in-memory database and the real providers replaced by a deterministic `StubExternalAuthProvider`. These cover account creation, reuse on second login, verified-email linking, the unverified-email *non*-linking case, unknown providers, invalid tokens, and the provider listing endpoint.

Two small production touches make that hosting possible: `Program.cs` exposes `public partial class Program { }` for the factory to reference, and the startup migration is guarded with `context.Database.IsRelational()` so a non-relational test database doesn't try to run migrations.

---

**Next:** back to [README](../README.md) — or return to [11 — Configuration & Options](11-configuration-and-options.md).
