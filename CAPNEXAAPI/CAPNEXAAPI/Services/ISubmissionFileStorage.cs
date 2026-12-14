namespace CAPNEXAAPI.Services;

public interface ISubmissionFileStorage
{
    Task UploadAsync(string storageKey, Stream content, long contentLength, string contentType, CancellationToken cancellationToken = default);
    Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default);
    Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default);
}
