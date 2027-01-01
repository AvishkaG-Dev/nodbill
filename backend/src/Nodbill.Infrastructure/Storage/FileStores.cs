using Nodbill.Application.Abstractions.Storage;

namespace Nodbill.Infrastructure.Storage;

/// <summary>Files in a private folder on this computer, for development and tests. A hosted API needs Azure Blob storage, which is not built yet.</summary>
public class FolderFileStore(string root) : IFileStore
{
    protected string Root => root;
    public bool IsReady => true;

    public async Task SaveAsync(string key, Stream content, CancellationToken ct)
    {
        var path = PathOf(key);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        await content.CopyToAsync(file, ct);
    }

    public Task<Stream?> OpenAsync(string key, CancellationToken ct) =>
        Task.FromResult<Stream?>(File.Exists(PathOf(key)) ? new FileStream(PathOf(key), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 81920, useAsync: true) : null);

    public Task DeleteAsync(string key)
    {
        if (File.Exists(PathOf(key))) File.Delete(PathOf(key));
        return Task.CompletedTask;
    }

    private string PathOf(string key)
    {
        var path = Path.GetFullPath(Path.Combine(root, key));
        return path.StartsWith(Path.GetFullPath(root) + Path.DirectorySeparatorChar, StringComparison.Ordinal) ? path : throw new ArgumentException("The key leaves the folder.", nameof(key));
    }
}

/// <summary>Everywhere else: refuses files, so none can end up on a server disk that is not private or backed up.</summary>
internal class FilesNotSetUp : IFileStore
{
    public bool IsReady => false;
    public Task SaveAsync(string key, Stream content, CancellationToken ct) => throw new InvalidOperationException("File storage is not set up.");
    public Task<Stream?> OpenAsync(string key, CancellationToken ct) => Task.FromResult<Stream?>(null);
    public Task DeleteAsync(string key) => Task.CompletedTask;
}
