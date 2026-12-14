using Microsoft.Extensions.Options;

namespace CAPNEXAAPI.Services;

public sealed class LocalFileSystemSubmissionFileStorage : ISubmissionFileStorage
{
    private readonly string _rootPath;

    public LocalFileSystemSubmissionFileStorage(
        IWebHostEnvironment environment,
        IOptions<SubmissionStorageOptions> options)
    {
        var configuredPath = options.Value.RootPath;
        _rootPath = Path.GetFullPath(Path.IsPathRooted(configuredPath)
            ? configuredPath
            : Path.Combine(environment.ContentRootPath, configuredPath));
        Directory.CreateDirectory(_rootPath);
    }

    public async Task UploadAsync(string storageKey, Stream content, long contentLength, string contentType, CancellationToken cancellationToken = default)
    {
        var path = GetSafePath(storageKey);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var destination = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        await content.CopyToAsync(destination, cancellationToken);
    }

    public Task DeleteAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var path = GetSafePath(storageKey);
        if (File.Exists(path)) File.Delete(path);
        return Task.CompletedTask;
    }

    public Task<Stream> OpenReadAsync(string storageKey, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Stream stream = new FileStream(GetSafePath(storageKey), FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous | FileOptions.SequentialScan);
        return Task.FromResult(stream);
    }

    private string GetSafePath(string storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey) || Path.IsPathRooted(storageKey))
            throw new InvalidOperationException("The submission storage key is invalid.");

        var normalizedKey = storageKey.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        if (normalizedKey.Split(Path.DirectorySeparatorChar).Any(part => part is ".." or "." or ""))
            throw new InvalidOperationException("The submission storage key is invalid.");

        var path = Path.GetFullPath(Path.Combine(_rootPath, normalizedKey));
        var rootWithSeparator = _rootPath.EndsWith(Path.DirectorySeparatorChar) ? _rootPath : _rootPath + Path.DirectorySeparatorChar;
        if (!path.StartsWith(rootWithSeparator, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("The submission storage key is outside the storage directory.");
        return path;
    }
}

public sealed class SubmissionStorageOptions
{
    public string RootPath { get; set; } = Path.Combine("App_Data", "submissions");
}

public sealed class SubmissionUploadOptions
{
    public const long DefaultMaximumFileSizeBytes = 25 * 1024 * 1024;

    public long MaximumFileSizeBytes { get; set; } = DefaultMaximumFileSizeBytes;
    public string[] AllowedExtensions { get; set; } = [".pdf", ".docx", ".pptx", ".xlsx", ".zip"];
}
