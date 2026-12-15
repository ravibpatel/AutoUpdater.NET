using System;
using System.IO;

namespace AutoUpdaterDotNET.IntegrationTests.Helpers;

/// <summary>
///     A new empty folder under the temp folder, deleted with everything in it when disposed.
/// </summary>
internal sealed class TempFolder : IDisposable
{
    public TempFolder()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "AutoUpdater.NET.IntegrationTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // A file that a test leaves locked or read-only only stays behind in the temp folder.
        }
    }

    public string GetPath(string relativePath)
    {
        return System.IO.Path.Combine(Path, relativePath);
    }

    /// <summary>
    ///     Writes a file, creating the folders it needs, and returns its full path.
    /// </summary>
    public string CreateFile(string relativePath, byte[] content)
    {
        string path = GetPath(relativePath);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllBytes(path, content);
        return path;
    }
}