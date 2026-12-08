namespace Atlas.Template.Core.Enums
{
    /// <summary>
    /// The kind of storage backend a configured vendor uses.
    /// The concrete S3-compatible service (Backblaze, IDrive, MinIO, ...)
    /// is described by the vendor's connection settings, not by this enum.
    /// </summary>
    public enum FileStorageProvider
    {
        Local,
        S3
    }
}
