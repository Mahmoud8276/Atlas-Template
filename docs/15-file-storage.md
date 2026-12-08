# 15 — File Storage

Atlas ships a storage abstraction that supports the local filesystem and any S3-compatible object store. The important part is not the list of vendors — it's that **the vendor and the visibility are chosen explicitly in code**, at the call site, and never inferred from a file's extension or MIME type.

```csharp
var storage = storageResolver.Get(StorageVendor.Local, StorageVisibility.Private);
```

That line says exactly where the file lives and who is allowed to read it. Nothing downstream has to guess.

## The two axes

A destination is the pair `(StorageVendor, StorageVisibility)`.

| Axis | Values | Meaning |
|---|---|---|
| Vendor | `Local`, `Backblaze`, `Idrive` | Where the bytes live. Extra S3-compatible vendors can be added through configuration without touching the enum. |
| Visibility | `Public`, `Private` | Whether the object is meant to be served directly, or only through a short-lived signed link. |

The four combinations behave differently:

| Destination | Stored under | Returned URL |
|---|---|---|
| Local + Public | A directory inside `wwwroot` | A static URL served by `UseStaticFiles()` |
| Local + Private | A directory outside `wwwroot` | A signed `/api/v1/files/{token}` link that expires |
| S3 + Public | A public bucket or CDN | `<PublicBaseUrl>/<key>` |
| S3 + Private | A private bucket | A presigned S3 GET URL that expires |

A file's folder is a logical name such as `UserImages` (see `StorageFolders`), not a routing rule. Store the returned **file name**, not a full URL, so the URL can be resolved again for the current destination.

## Configuration

Storage is bound from the `Storage` section into `StorageOptions`. `appsettings.json` contains the local-only shape; fill in the rest per environment or through user secrets/environment variables.

```jsonc
"Storage": {
  "BaseUrl": "https://localhost:7001",       // used for local URLs and email links
  "UrlSigningKey": "a-long-random-secret-at-least-32-characters",
  "Vendors": {
    "Local": {
      "Provider": "Local",
      "Public": {
        "RootPath": "wwwroot/files",          // must be inside wwwroot
        "RequestPath": "/files",              // static request path
        "MaxFileSizeBytes": 10485760,
        "UrlExpirationMinutes": 15
      },
      "Private": {
        "RootPath": "storage/private",        // must be outside wwwroot
        "MaxFileSizeBytes": 10485760,
        "UrlExpirationMinutes": 15
      }
    },
    "Backblaze": {
      "Provider": "S3",
      "S3": {
        "Region": "us-west-004",
        "ServiceUrl": "https://s3.us-west-004.backblazeb2.com",
        "AccessKey": "",
        "SecretKey": ""
      },
      "Public": {
        "BucketName": "atlas-public",
        "PublicBaseUrl": "https://cdn.example.com",
        "MaxFileSizeBytes": 10485760
      },
      "Private": {
        "BucketName": "atlas-private",
        "UrlExpirationMinutes": 15
      }
    }
  }
}
```

Only configure the vendors and destinations you actually use. A vendor may declare only `Public`, only `Private`, or both.

### Top-level settings

| Setting | Purpose |
|---|---|
| `BaseUrl` | Absolute application URL. Required whenever a local destination is configured; also used for email links. |
| `UrlSigningKey` | HMAC key for private local download links. Required whenever a local private destination is configured, and must be at least 32 characters. |

Generate a key with `openssl rand -base64 48`, or in PowerShell:

```powershell
[Convert]::ToBase64String((1..48 | ForEach-Object { Get-Random -Maximum 256 }))
```

### Vendor settings

| Setting | Purpose |
|---|---|
| `Provider` | `Local` or `S3`. |
| `S3` | Connection settings shared by that vendor's public and private destinations. |
| `Public` / `Private` | Destination settings. Local uses `RootPath`/`RequestPath`; S3 uses `BucketName`/`KeyPrefix`/`PublicBaseUrl`. |
| `MaxFileSizeBytes` | Upload limit per destination. Defaults to 10 MiB. |
| `UrlExpirationMinutes` | Lifetime of private local tokens and presigned S3 URLs. Defaults to 15 minutes. |

S3 connection settings:

| Setting | Purpose |
|---|---|
| `Region` | Required. The provider's region name, e.g. `us-west-004` for Backblaze B2 or `us-east-1` for IDrive e2. |
| `ServiceUrl` | Optional custom endpoint for non-AWS providers, e.g. `https://s3.us-west-004.backblazeb2.com` or `https://us-east-1.idrivee2.com`. Leave empty for AWS S3. |
| `ForcePathStyle` | Use path-style addressing when a provider or self-hosted gateway requires it (some MinIO setups). |
| `AccessKey` / `SecretKey` | Optional. Set both, or neither to use the default AWS credential chain (environment, profile, container/instance role). |
| `SessionToken` | Optional temporary-session token. |
| `DisablePayloadSigning` | Compatibility escape hatch for providers that reject the SDK's default payload signing. |

## Using storage

Inject `IStorageResolver`, resolve the destination once, and keep using the resulting `IFileStorage`.

```csharp
public sealed class DocumentService
{
    private readonly IFileStorage _privateFiles;

    public DocumentService(IStorageResolver storageResolver)
    {
        _privateFiles = storageResolver.Get(StorageVendor.Local, StorageVisibility.Private);
    }

    public async Task<string> SaveAsync(
        Stream content,
        string fileName,
        string contentType,
        CancellationToken cancellationToken)
    {
        var stored = await _privateFiles.UploadAsync(
            content,
            fileName,
            contentType,
            folder: "Documents",
            length: content.CanSeek ? content.Length : null,
            cancellationToken: cancellationToken);

        return stored.FileName; // persist this, not a URL
    }

    public Task<string> GetLinkAsync(string fileName, CancellationToken cancellationToken)
        => _privateFiles.GetUrlAsync(fileName, "Documents", cancellationToken);
}
```

`IFileStorage` exposes:

| Member | Behaviour |
|---|---|
| `UploadAsync` | Writes the stream and returns a `StoredFile` with the generated file name, folder, content type, size, and key. |
| `DeleteAsync` | Deletes the object if it exists; safe to call repeatedly. |
| `ExistsAsync` | Checks whether the object exists. |
| `GetUrlAsync` | Returns a public URL, a presigned S3 URL, or a signed private local URL depending on the destination's visibility. |
| `OpenReadAsync` | Opens the object for proxying through the API. Used by the private local endpoint and returns `null` when the object is missing. |

### Vendors without an enum value

The enum is a convenience for the vendors Atlas names out of the box. Any S3-compatible vendor configured under `Storage:Vendors` can be resolved by name:

```csharp
var storage = storageResolver.Get("CloudflareR2", StorageVisibility.Private);
```

The string overload is case-insensitive. Add a new vendor by adding a config entry with `"Provider": "S3"`; no code change or redeploy-time enum update is required.

## How the existing user images use it

`AccountService` and `UserService` resolve `(StorageVendor.Local, StorageVisibility.Public)` once and store only the generated file name in `AppUser.Image`. `UserDetailsMapping` resolves that name to a URL when a DTO is produced, so the same database row can point at local files today and an S3/CDN destination later.

There is no storage-specific database migration: existing entities keep storing the object name in their existing column. If you move user images to S3, change the two `storageResolver.Get(...)` calls to the desired vendor; keep the folder (`StorageFolders.UserImages`) and the value written to `AppUser.Image` unchanged.

## Private local files and signed links

A private local file must live outside `wwwroot`; startup validation rejects a private root under the web root because static file middleware would expose it.

The API serves such files through `GET /api/v1/files/{token}` (`FilesController`). The token is an HMAC-SHA256 capability token containing:

- the vendor name,
- the logical folder,
- the file name,
- the expiry timestamp.

`FileUrlSigner` signs the payload with `Storage:UrlSigningKey`, encodes it URL-safely, and validates signatures in constant time. Validation rejects malformed tokens, tampered signatures, and expired tokens. The endpoint is anonymous by design: possession of a valid, unexpired link is the authorization. Responses are marked `Cache-Control: private, no-store` and `X-Content-Type-Options: nosniff`.

Rotating `UrlSigningKey` invalidates every outstanding private local link, which is usually the desired behaviour if a key leaks.

## Private S3 files

Private S3 destinations never expose their bucket publicly. `GetUrlAsync` calls `GetPreSignedURL` and returns a time-limited GET URL. The bucket should deny public access; the application's credentials only need the object permissions it actually uses (`PutObject`, `GetObject`, `DeleteObject`, `GetObjectMetadata`).

Public S3 destinations are the opposite: the bucket (or a CDN in front of it) is publicly readable, and `PublicBaseUrl` is the address clients use. `PublicBaseUrl` is required for public S3 destinations so the application never has to guess a provider-specific URL shape.

## Startup validation

`StorageOptionsValidator` runs with `ValidateOnStart()`, so misconfiguration fails during startup instead of on the first upload:

- At least one vendor must be configured.
- Every vendor must have a valid `Provider` and at least one destination.
- Local public roots must be inside `wwwroot`; local private roots must be outside it and different from the public root.
- Local destinations require `Storage:BaseUrl`.
- A local private destination requires `Storage:UrlSigningKey` of at least 32 characters.
- S3 vendors require a region, complete credentials (both access key and secret, or neither), a valid `ServiceUrl` if supplied, and a bucket for each configured destination.
- A public S3 destination requires `PublicBaseUrl`; public and private S3 buckets must be different.
- Upload limits and URL expirations must be positive.

## Operational notes

- Supply S3 credentials through environment variables or user secrets; never commit them.
- Always pass the file length when you know it. Local storage also checks the bytes actually written, but S3 can only enforce the limit against the supplied length.
- The first pass intentionally does not whitelist content types. If your feature accepts user-supplied files, validate allowed types in that feature's FluentValidation validator.
- Public local files are only as safe as the static file configuration; keep anything sensitive on the private destination.
- A reverse proxy/CDN that serves `PublicBaseUrl` must preserve object keys and URL-escaped characters.

## Tests

The storage layer is covered by unit and integration tests:

- `test/Atlas.Template.UnitTests/Storage/StorageOptionsValidatorTests.cs`
- `test/Atlas.Template.UnitTests/Storage/FileUrlSignerTests.cs`
- `test/Atlas.Template.UnitTests/Storage/FileKeyBuilderTests.cs`
- `test/Atlas.Template.UnitTests/Storage/LocalFileStorageTests.cs`
- `test/Atlas.Template.UnitTests/Storage/S3FileStorageTests.cs`
- `test/Atlas.Template.UnitTests/Storage/S3ClientFactoryTests.cs`
- `test/Atlas.Template.UnitTests/Storage/StorageResolverTests.cs`
- `test/Atlas.Template.IntegrationTests/PrivateFileEndpointTests.cs`

The S3 tests build clients and presigned URLs offline; they never call a real bucket. The integration test uploads to real local private storage and downloads through the signed endpoint.

**Next:** [11 — Configuration & Options](11-configuration-and-options.md) or back to the [README](../README.md).
