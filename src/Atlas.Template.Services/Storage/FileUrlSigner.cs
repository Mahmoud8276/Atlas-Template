using Atlas.Template.Core.Interfaces;
using Atlas.Template.Core.Models;
using Atlas.Template.Core.Options;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using System;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Atlas.Template.Services.Storage
{
    /// <summary>
    /// HMAC-SHA256 capability tokens for private local files. The token payload
    /// carries the vendor, folder, file name and expiry; the signature prevents
    /// tampering. Validation is constant-time and rejects expired tokens.
    /// </summary>
    public sealed class FileUrlSigner : IFileUrlSigner
    {
        private readonly StorageOptions _options;

        public FileUrlSigner(IOptions<StorageOptions> options)
        {
            _options = options.Value;
        }

        public string CreateToken(
            string vendorName,
            string folder,
            string fileName,
            TimeSpan lifetime)
        {
            if (string.IsNullOrWhiteSpace(_options.UrlSigningKey))
                throw new InvalidOperationException(
                    "Storage:UrlSigningKey is required to create private local download links.");

            var expiresAt = DateTimeOffset.UtcNow.Add(lifetime);
            var payload = string.Join(
                '\n',
                vendorName ?? string.Empty,
                (folder ?? string.Empty).Replace('\n', ' '),
                (fileName ?? string.Empty).Replace('\n', ' '),
                expiresAt.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));

            var payloadBytes = Encoding.UTF8.GetBytes(payload);
            var signature = Sign(payloadBytes);

            return $"{WebEncoders.Base64UrlEncode(payloadBytes)}.{WebEncoders.Base64UrlEncode(signature)}";
        }

        public bool TryValidate(string token, out FileUrlPayload? payload)
        {
            payload = null;

            if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(_options.UrlSigningKey))
                return false;

            var parts = token.Split('.');
            if (parts.Length != 2)
                return false;

            byte[] payloadBytes;
            byte[] providedSignature;

            try
            {
                payloadBytes = WebEncoders.Base64UrlDecode(parts[0]);
                providedSignature = WebEncoders.Base64UrlDecode(parts[1]);
            }
            catch (FormatException)
            {
                return false;
            }

            var expectedSignature = Sign(payloadBytes);
            if (!CryptographicOperations.FixedTimeEquals(providedSignature, expectedSignature))
                return false;

            string text;
            try
            {
                text = Encoding.UTF8.GetString(payloadBytes);
            }
            catch (ArgumentException)
            {
                return false;
            }

            var fields = text.Split('\n');
            if (fields.Length != 4)
                return false;

            if (!long.TryParse(fields[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var expiresUnix))
                return false;

            DateTimeOffset expiresAt;
            try
            {
                expiresAt = DateTimeOffset.FromUnixTimeSeconds(expiresUnix);
            }
            catch (ArgumentOutOfRangeException)
            {
                return false;
            }

            if (expiresAt <= DateTimeOffset.UtcNow)
                return false;

            payload = new FileUrlPayload(fields[0], fields[1], fields[2], expiresAt);
            return true;
        }

        private byte[] Sign(byte[] payloadBytes)
            => HMACSHA256.HashData(Encoding.UTF8.GetBytes(_options.UrlSigningKey), payloadBytes);
    }
}
