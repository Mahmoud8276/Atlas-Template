using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Exceptions;
using Atlas.Template.Core.Interfaces;
using Atlas.Template.Core.Models;
using Atlas.Template.Core.Options;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Atlas.Template.Services.Storage
{
    /// <summary>
    /// Local filesystem storage. Public destinations live under wwwroot and are
    /// served by the static file middleware; private destinations live outside
    /// wwwroot and are only reachable through signed download links.
    /// </summary>
    public sealed class LocalFileStorage : IFileStorage
    {
        private readonly StorageLocationOptions _location;
        private readonly StorageOptions _storageOptions;
        private readonly IFileUrlSigner _urlSigner;
        private readonly string _rootPath;
        private readonly string _rootPathWithSeparator;

        public LocalFileStorage(
            string vendorName,
            StorageVisibility visibility,
            StorageLocationOptions location,
            StorageOptions storageOptions,
            IFileUrlSigner urlSigner)
        {
            VendorName = vendorName;
            Visibility = visibility;
            _location = location ?? throw new ArgumentNullException(nameof(location));
            _storageOptions = storageOptions ?? throw new ArgumentNullException(nameof(storageOptions));
            _urlSigner = urlSigner ?? throw new ArgumentNullException(nameof(urlSigner));

            if (string.IsNullOrWhiteSpace(location.RootPath))
                throw new InvalidOperationException($"Storage vendor '{vendorName}' has no local root path configured.");

            _rootPath = Path.GetFullPath(Path.IsPathRooted(location.RootPath)
                ? location.RootPath
                : Path.Combine(Directory.GetCurrentDirectory(), location.RootPath));

            _rootPath = _rootPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            _rootPathWithSeparator = _rootPath + Path.DirectorySeparatorChar;
        }

        public string VendorName { get; }

        public StorageVisibility Visibility { get; }

        public async Task<StoredFile> UploadAsync(
            Stream content,
            string fileName,
            string contentType,
            string folder,
            long? length = null,
            CancellationToken cancellationToken = default)
        {
            if (content is null)
                throw new ArgumentNullException(nameof(content));

            EnsureWithinSizeLimit(length);

            var storedFileName = FileKeyBuilder.CreateFileName(fileName);
            var folderName = NormalizeFolder(folder);
            var path = GetSafePath(folderName, storedFileName);

            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            await using (var file = new FileStream(
                path,
                FileMode.Create,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                useAsync: true))
            {
                await content.CopyToAsync(file, cancellationToken);
            }

            var size = new FileInfo(path).Length;
            if (size > _location.MaxFileSizeBytes)
            {
                File.Delete(path);
                throw new BadRequestException(
                    $"File exceeds the maximum allowed size of {_location.MaxFileSizeBytes} bytes.");
            }

            return new StoredFile
            {
                FileName = storedFileName,
                Folder = folderName,
                ContentType = contentType,
                Size = size
            };
        }

        public Task DeleteAsync(
            string fileName,
            string folder,
            CancellationToken cancellationToken = default)
        {
            var path = GetSafePath(folder, fileName);
            if (File.Exists(path))
                File.Delete(path);

            return Task.CompletedTask;
        }

        public Task<bool> ExistsAsync(
            string fileName,
            string folder,
            CancellationToken cancellationToken = default)
            => Task.FromResult(File.Exists(GetSafePath(folder, fileName)));

        public Task<string> GetUrlAsync(
            string fileName,
            string folder,
            CancellationToken cancellationToken = default)
        {
            var safeFileName = Path.GetFileName(fileName);
            if (string.IsNullOrWhiteSpace(safeFileName))
                throw new BadRequestException("File name is required.");

            var folderName = NormalizeFolder(folder);

            if (Visibility == StorageVisibility.Public)
                return Task.FromResult(BuildPublicUrl(folderName, safeFileName));

            var baseUrl = RequireBaseUrl();
            var token = _urlSigner.CreateToken(
                VendorName,
                folderName,
                safeFileName,
                TimeSpan.FromMinutes(_location.UrlExpirationMinutes));

            return Task.FromResult($"{baseUrl}/api/v1/files/{token}");
        }

        public Task<StoredFileContent?> OpenReadAsync(
            string fileName,
            string folder,
            CancellationToken cancellationToken = default)
        {
            var path = GetSafePath(folder, fileName);
            if (!File.Exists(path))
                return Task.FromResult<StoredFileContent?>(null);

            var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 81920,
                useAsync: true);

            return Task.FromResult<StoredFileContent?>(
                new StoredFileContent(stream, StorageContentTypes.FromFileName(fileName)));
        }

        private void EnsureWithinSizeLimit(long? length)
        {
            if (length.HasValue && length.Value > _location.MaxFileSizeBytes)
                throw new BadRequestException(
                    $"File exceeds the maximum allowed size of {_location.MaxFileSizeBytes} bytes.");
        }

        private string BuildPublicUrl(string folder, string fileName)
        {
            var baseUrl = RequireBaseUrl();
            var requestPath = string.IsNullOrWhiteSpace(_location.RequestPath)
                ? "/files"
                : _location.RequestPath;

            var segments = requestPath
                .Replace('\\', '/')
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Concat(folder.Split('/', StringSplitOptions.RemoveEmptyEntries))
                .Concat(new[] { fileName })
                .Select(Uri.EscapeDataString);

            return $"{baseUrl}/{string.Join('/', segments)}";
        }

        private string RequireBaseUrl()
        {
            if (string.IsNullOrWhiteSpace(_storageOptions.BaseUrl))
                throw new InvalidOperationException(
                    "Storage:BaseUrl is required to build local file URLs.");

            return _storageOptions.BaseUrl.TrimEnd('/');
        }

        private string GetSafePath(string folder, string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                throw new BadRequestException("File name is required.");

            var safeFileName = Path.GetFileName(fileName);
            if (string.IsNullOrWhiteSpace(safeFileName))
                throw new BadRequestException("File name is required.");

            var combined = Path.Combine(_rootPath, NormalizeFolder(folder), safeFileName);
            var fullPath = Path.GetFullPath(combined);

            if (!IsUnderRoot(fullPath))
                throw new BadRequestException("Invalid file path.");

            return fullPath;
        }

        private bool IsUnderRoot(string path)
            => string.Equals(path, _rootPath, StringComparison.OrdinalIgnoreCase)
               || path.StartsWith(_rootPathWithSeparator, StringComparison.OrdinalIgnoreCase);

        private static string NormalizeFolder(string? folder)
        {
            if (string.IsNullOrWhiteSpace(folder))
                return string.Empty;

            var invalid = Path.GetInvalidFileNameChars();
            var segments = folder
                .Replace('\\', '/')
                .Split('/', StringSplitOptions.RemoveEmptyEntries)
                .Where(segment => segment != "." && segment != ".." && !segment.Contains(':'))
                .Select(segment => new string(segment.Where(character => !invalid.Contains(character)).ToArray()))
                .Where(segment => !string.IsNullOrWhiteSpace(segment));

            return string.Join('/', segments);
        }
    }
}
