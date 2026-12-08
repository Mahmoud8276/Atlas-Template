using Atlas.Template.Core.Enums;

namespace Atlas.Template.Core.Interfaces
{
    /// <summary>
    /// Resolves a storage destination for an explicitly chosen vendor and
    /// visibility. Implementations cache one instance per pair.
    /// </summary>
    public interface IStorageResolver
    {
        IFileStorage Get(StorageVendor vendor, StorageVisibility visibility);

        /// <summary>
        /// Resolves a vendor configured by name. Supports S3-compatible providers
        /// that are added through configuration without extending the enum.
        /// </summary>
        IFileStorage Get(string vendor, StorageVisibility visibility);
    }
}
