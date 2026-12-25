namespace ChowkBeram.Common.Storage;

public sealed record StorageObject(string Key, string ContentType, long Length);

public interface IObjectStorage
{
    Task<Uri> PutAsync(string key, Stream content, string contentType, CancellationToken cancellationToken = default);
    Task<Stream> OpenReadAsync(string key, CancellationToken cancellationToken = default);
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);
}
