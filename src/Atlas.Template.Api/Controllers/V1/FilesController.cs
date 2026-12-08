using Asp.Versioning;
using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Threading;
using System.Threading.Tasks;

namespace Atlas.Template.Api.Controllers.V1
{
    /// <summary>
    /// Serves private local files through short-lived signed links. The token is
    /// the capability: no authentication is required, but the link expires and
    /// cannot be tampered with.
    /// </summary>
    [ApiVersion("1.0")]
    public class FilesController : BaseController
    {
        private readonly IStorageResolver _storageResolver;
        private readonly IFileUrlSigner _urlSigner;

        public FilesController(IStorageResolver storageResolver, IFileUrlSigner urlSigner)
        {
            _storageResolver = storageResolver;
            _urlSigner = urlSigner;
        }

        // GET api/v1/files/{token}
        [AllowAnonymous]
        [HttpGet("{token}")]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> Download(string token, CancellationToken cancellationToken)
        {
            if (!_urlSigner.TryValidate(token, out var payload) || payload is null)
                return Unauthorized();

            var storage = _storageResolver.Get(payload.VendorName, StorageVisibility.Private);
            var file = await storage.OpenReadAsync(payload.FileName, payload.Folder, cancellationToken);

            if (file is null)
                return NotFound();

            // The response stream must stay alive until the result is written.
            // Registering the wrapper ensures the stream (and any S3 response)
            // is disposed after the response completes.
            HttpContext.Response.RegisterForDisposeAsync(file);

            Response.Headers["X-Content-Type-Options"] = "nosniff";
            Response.Headers["Cache-Control"] = "private, no-store";

            return File(file.Content, file.ContentType, enableRangeProcessing: true);
        }
    }
}
