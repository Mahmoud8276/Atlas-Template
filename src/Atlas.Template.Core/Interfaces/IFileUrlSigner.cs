using Atlas.Template.Core.Models;
using System;

namespace Atlas.Template.Core.Interfaces
{
    /// <summary>
    /// Creates and validates short-lived capability tokens for private local
    /// files, mirroring the S3 presigned-URL model.
    /// </summary>
    public interface IFileUrlSigner
    {
        string CreateToken(
            string vendorName,
            string folder,
            string fileName,
            TimeSpan lifetime);

        bool TryValidate(string token, out FileUrlPayload? payload);
    }
}
