namespace Atlas.Template.Core.Models
{
    /// <summary>
    /// The result of a successful upload. Only <see cref="FileName"/> should be
    /// persisted; URLs are resolved per vendor and visibility when needed.
    /// </summary>
    public sealed class StoredFile
    {
        public required string FileName { get; init; }

        public required string Folder { get; init; }

        public required string ContentType { get; init; }

        public long Size { get; init; }

        /// <summary>Object key relative to the destination root/bucket.</summary>
        public string Key
            => string.IsNullOrWhiteSpace(Folder) ? FileName : $"{Folder}/{FileName}";
    }
}
