using Nodbill.Infrastructure.Storage;

namespace Nodbill.TestHost;

/// <summary>The development file store in its own temporary folder, removed when the test host stops.</summary>
public sealed class TestFiles() : FolderFileStore(Path.Combine(Path.GetTempPath(), $"nodbill-test-files-{Guid.NewGuid():N}")), IDisposable
{
    public int Count => Directory.Exists(Root) ? Directory.GetFiles(Root, "*", SearchOption.AllDirectories).Length : 0;

    public void Dispose()
    {
        if (Directory.Exists(Root)) Directory.Delete(Root, recursive: true);
    }
}
