using System;
using System.IO;
using System.Linq;

namespace Atlas.Template.Services.Storage
{
    /// <summary>
    /// Creates safe object names and keys. Pure functions so the rules can be
    /// unit-tested without touching a filesystem or an S3 endpoint.
    /// </summary>
    public static class FileKeyBuilder
    {
        private const int MaxBaseNameLength = 80;

        /// <summary>
        /// Generates a collision-resistant name while preserving a safe extension
        /// and a readable part of the original file name.
        /// </summary>
        public static string CreateFileName(string? originalFileName)
            => $"{Guid.NewGuid():N}_{Sanitize(originalFileName)}";

        public static string Sanitize(string? originalFileName)
        {
            var name = Path.GetFileName(originalFileName ?? string.Empty);
            var invalid = Path.GetInvalidFileNameChars().Concat(new[] { '/', '\\' }).ToHashSet();

            var cleaned = new string(name.Where(character => !invalid.Contains(character)).ToArray()).Trim();
            if (string.IsNullOrWhiteSpace(cleaned))
                cleaned = "file";

            var extension = Path.GetExtension(cleaned);
            if (extension.Length > 16)
                extension = string.Empty;

            var baseName = Path.GetFileNameWithoutExtension(cleaned);
            if (baseName.Length > MaxBaseNameLength)
                baseName = baseName.Substring(0, MaxBaseNameLength);

            if (string.IsNullOrWhiteSpace(baseName))
                baseName = "file";

            return $"{baseName}{extension}";
        }

        /// <summary>
        /// Combines an optional prefix, a logical folder, and a file name into a
        /// normalized object key.
        /// </summary>
        public static string BuildKey(string? prefix, string? folder, string fileName)
        {
            var parts = new[] { prefix, folder, fileName }
                .Where(part => !string.IsNullOrWhiteSpace(part))
                .SelectMany(part => part!
                    .Replace('\\', '/')
                    .Split('/', StringSplitOptions.RemoveEmptyEntries))
                .Select(part => part.Trim())
                .Where(part => part.Length > 0);

            return string.Join('/', parts);
        }
    }
}
