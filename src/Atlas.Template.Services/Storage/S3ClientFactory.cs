using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Atlas.Template.Core.Options;
using System;
using System.Collections.Concurrent;

namespace Atlas.Template.Services.Storage
{
    /// <summary>
    /// Builds one S3 client per configured vendor. Clients are thread-safe and
    /// reused for the lifetime of the application. Conditions that require a
    /// custom endpoint (Backblaze B2, IDrive e2, MinIO, R2, ...) are handled here.
    /// </summary>
    public sealed class S3ClientFactory
    {
        private readonly ConcurrentDictionary<string, IAmazonS3> _clients
            = new ConcurrentDictionary<string, IAmazonS3>(StringComparer.OrdinalIgnoreCase);

        public IAmazonS3 GetClient(string vendorName, S3ConnectionOptions connection)
            => _clients.GetOrAdd(vendorName, _ => Create(connection));

        private static IAmazonS3 Create(S3ConnectionOptions connection)
        {
            if (connection is null)
                throw new ArgumentNullException(nameof(connection));

            if (string.IsNullOrWhiteSpace(connection.Region))
                throw new InvalidOperationException("S3:Region is required to create an S3 client.");

            var config = new AmazonS3Config
            {
                ForcePathStyle = connection.ForcePathStyle
            };

            // Custom endpoints (B2, IDrive e2, MinIO, R2) use ServiceURL and
            // AuthenticationRegion; AWS uses the standard regional endpoint.
            if (!string.IsNullOrWhiteSpace(connection.ServiceUrl))
            {
                config.ServiceURL = connection.ServiceUrl;
                config.AuthenticationRegion = connection.Region;
            }
            else
            {
                config.RegionEndpoint = RegionEndpoint.GetBySystemName(connection.Region);
            }

            if (!string.IsNullOrWhiteSpace(connection.AccessKey))
            {
                AWSCredentials credentials = string.IsNullOrWhiteSpace(connection.SessionToken)
                    ? new BasicAWSCredentials(connection.AccessKey, connection.SecretKey ?? string.Empty)
                    : new SessionAWSCredentials(
                        connection.AccessKey,
                        connection.SecretKey ?? string.Empty,
                        connection.SessionToken);

                return new AmazonS3Client(credentials, config);
            }

            // Empty credentials intentionally fall back to the default AWS chain
            // (environment variables, shared profile, container/instance role).
            return new AmazonS3Client(config);
        }
    }
}
