using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Models;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Atlas.Template.Core.Interfaces
{
    /// <summary>
    /// A storage destination bound to one vendor and one visibility.
    /// Resolve an instance through <see cref="IStorageResolver"/> and choose the
    /// vendor and visibility explicitly at the call site; the file type never
    /// decides where a file is stored.
    /// </summary>
    public interface IFileStorage
    {
        /// <summary>
        /// The configured vendor name, e.g. "Local", "Backblaze" or any
        /// S3-compatible vendor added through configuration.
        /// </summary>
        string VendorName { get; }

        StorageVisibility Visibility { get; }

        /// <summary>
        /// Stores a file under <paramref name="folder"/> and returns the generated
        /// file name. Persist <see cref="StoredFile.FileName"/> (not a full URL) so
        /// the URL can be resolved for the current vendor.
        /// </summary>
        Task<StoredFile> UploadAsync(
            Stream content,
            string fileName,
            string contentType,
            string folder,
            long? length = null,
            CancellationToken cancellationToken = default);

        Task DeleteAsync(
            string fileName,
            string folder,
            CancellationToken cancellationToken = default);

        Task<bool> ExistsAsync(
            string fileName,
            string folder,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns a public URL, a presigned S3 URL, or a signed private local URL
        /// depending on the bound visibility.
        /// </summary>
        Task<string> GetUrlAsync(
            string fileName,
            string folder,
            CancellationToken cancellationToken = default);

        /// <summary>
        /// Opens a file for proxying through the API. Used by the signed private
        /// local download endpoint; returns null when the object does not exist.
        /// </summary>
        Task<StoredFileContent?> OpenReadAsync(
            string fileName,
            string folder,
            CancellationToken cancellationToken = default);
    }
}
