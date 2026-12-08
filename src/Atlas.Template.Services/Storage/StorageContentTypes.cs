using System;
using System.Collections.Generic;
using System.IO;

namespace Atlas.Template.Services.Storage
{
    /// <summary>
    /// Best-effort content type for files streamed back by the API. Uploads
    /// persist only the object name, so the type is inferred from the extension.
    /// </summary>
    public static class StorageContentTypes
    {
        private static readonly Dictionary<string, string> Map =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                [".jpg"] = "image/jpeg",
                [".jpeg"] = "image/jpeg",
                [".png"] = "image/png",
                [".gif"] = "image/gif",
                [".webp"] = "image/webp",
                [".bmp"] = "image/bmp",
                [".svg"] = "image/svg+xml",
                [".pdf"] = "application/pdf",
                [".txt"] = "text/plain",
                [".json"] = "application/json",
                [".csv"] = "text/csv",
                [".doc"] = "application/msword",
                [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                [".xls"] = "application/vnd.ms-excel",
                [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                [".zip"] = "application/zip"
            };

        public static string FromFileName(string fileName)
            => Map.TryGetValue(Path.GetExtension(fileName), out var contentType)
                ? contentType
                : "application/octet-stream";
    }
}
