using Amazon.S3;
using Amazon.S3.Model;
using Atlas.Template.Core.Enums;
using Atlas.Template.Core.Exceptions;
using Atlas.Template.Core.Interfaces;
using Atlas.Template.Core.Models;
using Atlas.Template.Core.Options;
using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;

namespace Atlas.Template.Services.Storage
{
    /// <summary>
    /// S3-compatible storage. One instance is bound to a vendor and visibility:
    /// public destinations expose objects through the configured public base URL,
    /// private destinations hand out short-lived presigned GET URLs.
    /// </summary>
    public sealed class S3FileStorage : IFileStorage
    {
        private readonly StorageLocationOptions _location;
        private readonly S3ConnectionOptions _connection;
        private readonly IAmazonS3 _client;
        private readonly string _bucketName;

        public S3FileStorage(
            string vendorName,
            StorageVisibility visibility,
            StorageLocationOptions location,
            S3ConnectionOptions connection,
            IAmazonS3 client)
        {
            VendorName = vendorName;
            Visibility = visibility;
            _location = location ?? throw new ArgumentNullException(nameof(location));
            _connection = connection ?? throw new ArgumentNullException(nameof(connection));
            _client = client ?? throw new ArgumentNullException(nameof(client));

            if (string.IsNullOrWhiteSpace(location.BucketName))
                throw new InvalidOperationException($"Storage vendor '{vendorName}' has no S3 bucket configured.");

            _bucketName = location.BucketName;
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
            var key = FileKeyBuilder.BuildKey(_location.KeyPrefix, folder, storedFileName);

            var request = new PutObjectRequest
            {
                BucketName = _bucketName,
                Key = key,
                InputStream = content,
                ContentType = contentType,
                AutoCloseStream = false,
                DisablePayloadSigning = _connection.DisablePayloadSigning
            };

            await _client.PutObjectAsync(request, cancellationToken);

            return new StoredFile
            {
                FileName = storedFileName,
                Folder = folder ?? string.Empty,
                ContentType = contentType,
                Size = length ?? (content.CanSeek ? content.Length : 0)
            };
        }

        public async Task DeleteAsync(
            string fileName,
            string folder,
            CancellationToken cancellationToken = default)
        {
            var key = BuildKey(folder, fileName);

            await _client.DeleteObjectAsync(new DeleteObjectRequest
            {
                BucketName = _bucketName,
                Key = key
            }, cancellationToken);
        }

        public async Task<bool> ExistsAsync(
            string fileName,
            string folder,
            CancellationToken cancellationToken = default)
        {
            var key = BuildKey(folder, fileName);

            try
            {
                await _client.GetObjectMetadataAsync(_bucketName, key, cancellationToken);
                return true;
            }
            catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
            {
                return false;
            }
        }

        public Task<string> GetUrlAsync(
            string fileName,
            string folder,
            CancellationToken cancellationToken = default)
        {
            var key = BuildKey(folder, fileName);

            if (Visibility == StorageVisibility.Public)
                return Task.FromResult(BuildPublicUrl(key));

            var request = new GetPreSignedUrlRequest
            {
                BucketName = _bucketName,
                Key = key,
                Verb = HttpVerb.GET,
                Expires = DateTime.UtcNow.AddMinutes(_location.UrlExpirationMinutes)
            };

            return Task.FromResult(_client.GetPreSignedURL(request));
        }

        public async Task<StoredFileContent?> OpenReadAsync(
            string fileName,
            string folder,
            CancellationToken cancellationToken = default)
        {
            var key = BuildKey(folder, fileName);

            try
            {
                var response = await _client.GetObjectAsync(_bucketName, key, cancellationToken);

                return new StoredFileContent(
                    response.ResponseStream,
                    response.Headers.ContentType ?? StorageContentTypes.FromFileName(fileName),
                    () =>
                    {
                        response.Dispose();
                        return ValueTask.CompletedTask;
                    });
            }
            catch (AmazonS3Exception exception) when (exception.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        }

        private string BuildKey(string folder, string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                throw new BadRequestException("File name is required.");

            return FileKeyBuilder.BuildKey(_location.KeyPrefix, folder, Path.GetFileName(fileName));
        }

        private string BuildPublicUrl(string key)
        {
            if (string.IsNullOrWhiteSpace(_location.PublicBaseUrl))
                throw new InvalidOperationException(
                    "PublicBaseUrl is required to build public S3 object URLs.");

            var baseUrl = _location.PublicBaseUrl.TrimEnd('/');
            var escapedKey = string.Join(
                '/',
                key.Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.EscapeDataString));

            return $"{baseUrl}/{escapedKey}";
        }

        private void EnsureWithinSizeLimit(long? length)
        {
            if (length.HasValue && length.Value > _location.MaxFileSizeBytes)
                throw new BadRequestException(
                    $"File exceeds the maximum allowed size of {_location.MaxFileSizeBytes} bytes.");
        }
    }
}
