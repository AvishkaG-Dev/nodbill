namespace Nodbill.Application.Abstractions.Storage;

/// <summary>Private file contents. It knows nothing about permissions: services check them first, every time.</summary>
public interface IFileStore
{
    /// <summary>False when this server has no place for files yet.</summary>
    bool IsReady { get; }
    Task SaveAsync(string key, Stream content, CancellationToken ct);
    /// <summary>The content, or nothing when it is missing.</summary>
    Task<Stream?> OpenAsync(string key, CancellationToken ct);
    Task DeleteAsync(string key);
}
