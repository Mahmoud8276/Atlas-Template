using System;
using System.IO;
using System.Threading.Tasks;

namespace Atlas.Template.Core.Models
{
    /// <summary>
    /// A readable file returned by <c>IFileStorage.OpenReadAsync</c>. Dispose it
    /// to release the underlying stream (and, for S3, the HTTP response).
    /// </summary>
    public sealed class StoredFileContent : IAsyncDisposable
    {
        private readonly Func<ValueTask>? _onDispose;

        public StoredFileContent(
            Stream content,
            string contentType,
            Func<ValueTask>? onDispose = null)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
            ContentType = contentType;
            _onDispose = onDispose;
        }

        public Stream Content { get; }

        public string ContentType { get; }

        public ValueTask DisposeAsync()
        {
            if (_onDispose is not null)
                return _onDispose();

            return Content.DisposeAsync();
        }
    }
}
