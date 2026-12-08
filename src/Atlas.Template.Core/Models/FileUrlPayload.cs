using Atlas.Template.Core.Enums;
using System;

namespace Atlas.Template.Core.Models
{
    /// <summary>
    /// The validated contents of a private local download token.
    /// </summary>
    public sealed record FileUrlPayload(
        StorageVendor Vendor,
        string Folder,
        string FileName,
        DateTimeOffset ExpiresAt);
}
