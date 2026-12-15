using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using ZipExtractor.Properties;

namespace ZipExtractor;

/// <summary>
///     Extracts the update zip into the app folder. The caller shows the progress and asks the user about files in use.
/// </summary>
public class UpdateExtractor
{
    private const int MaxRetries = 2;

    private readonly string _zipPath;

    public UpdateExtractor(string zipPath, string extractionPath)
    {
        _zipPath = zipPath;

        // GetDestinationPath needs the full path with a trailing separator. Without the separator, a path
        // like "C:\App.Evil\x" would pass as being inside "C:\App".
        ExtractionPath = Path.GetFullPath(extractionPath);
        if (!ExtractionPath.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
        {
            ExtractionPath += Path.DirectorySeparatorChar;
        }
    }

    /// <summary>
    ///     Full path of the app folder, ending with a separator.
    /// </summary>
    public string ExtractionPath { get; }

    public TextWriter Log { get; set; } = TextWriter.Null;

    /// <summary>
    ///     Receives the percentage done and the text to show. It's called on the extracting thread.
    /// </summary>
    public Action<int, string> ReportProgress { get; set; } = (_, _) => { };

    /// <summary>
    ///     Decides about a file that another program holds: true retries it, false stops the update. By default, the
    ///     update stops.
    /// </summary>
    public Func<Process, string, bool> FileInUse { get; set; } = (_, _) => false;

    /// <summary>
    ///     Extracts every entry of the zip file, and first empties the app folder if clearAppDirectory is true. It stops
    ///     before the next entry once the token is cancelled.
    /// </summary>
    public void Extract(bool clearAppDirectory, CancellationToken cancellationToken = default)
    {
        using ZipArchive archive = ZipFile.OpenRead(_zipPath);

        ReadOnlyCollection<ZipArchiveEntry> entries = archive.Entries;

        // Resolve every destination before touching the disk, so an archive with an entry that
        // escapes the extraction path is rejected without clearing or partially updating the app.
        var destinationPaths = new string[entries.Count];
        for (var index = 0; index < entries.Count; index++)
        {
            string entryName = entries[index].FullName;
            destinationPaths[index] = GetDestinationPath(entryName) ??
                                      throw new InvalidDataException(
                                          $"The zip entry \"{entryName}\" would be extracted outside of \"{ExtractionPath}\", so the update was aborted.");
        }

        var progress = 0;

        if (clearAppDirectory)
        {
            Log.WriteLine($"Removing all files and folders from \"{ExtractionPath}\".");

            // The update can be downloaded into the app folder, and the zip and ZipExtractor are in use,
            // so deleting them would stop the update halfway. GetFullPath expands short names like PROGRA~1.
            ClearDirectory(new DirectoryInfo(ExtractionPath),
                [Path.GetFullPath(_zipPath), Path.GetFullPath(Application.ExecutablePath)]);
        }

        Log.WriteLine($"Found total of {entries.Count} files and folders inside the zip file.");

        for (var index = 0; index < entries.Count; index++)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                break;
            }

            ZipArchiveEntry entry = entries[index];

            string currentFile = string.Format(Resources.CurrentFileExtracting, entry.FullName);
            ReportProgress(progress, currentFile);
            var retries = 0;
            var notCopied = true;
            while (notCopied)
            {
                string filePath = destinationPaths[index];
                try
                {
                    if (entry.IsDirectory())
                    {
                        // An empty folder is only in the zip as a directory entry.
                        Directory.CreateDirectory(filePath);
                    }
                    else
                    {
                        string parentDirectory = Path.GetDirectoryName(filePath);
                        if (parentDirectory != null)
                        {
                            if (!Directory.Exists(parentDirectory))
                            {
                                Directory.CreateDirectory(parentDirectory);
                            }
                        }
                        else
                        {
                            throw new ArgumentNullException($"parentDirectory is null for \"{filePath}\"!");
                        }

                        MakeWritable(new FileInfo(filePath));

                        using (Stream destination = File.Open(filePath, FileMode.OpenOrCreate, FileAccess.Write,
                                   FileShare.None))
                        {
                            using Stream stream = entry.Open();
                            stream.CopyTo(destination);
                            destination.SetLength(destination.Position);
                        }

                        File.SetLastWriteTime(filePath, entry.LastWriteTime.DateTime);
                    }

                    notCopied = false;
                }
                catch (IOException exception)
                {
                    const int errorSharingViolation = 0x20;
                    const int errorLockViolation = 0x21;
                    int errorCode = Marshal.GetHRForException(exception) & 0x0000FFFF;
                    if (errorCode is not (errorSharingViolation or errorLockViolation))
                    {
                        throw;
                    }

                    // A program that is closing can still hold the file for a moment, so the first failure
                    // only waits.
                    if (retries == 0)
                    {
                        retries++;
                        Thread.Sleep(5000);
                        continue;
                    }

                    List<Process> lockingProcesses = null;
                    try
                    {
                        lockingProcesses = FileUtil.WhoIsLocking(filePath);
                    }
                    catch (Exception)
                    {
                        // ignored
                    }

                    // With no program to name, the user isn't asked. The file is often released a moment
                    // later, so the copy is tried again after a pause.
                    if (lockingProcesses == null || lockingProcesses.Count == 0)
                    {
                        if (retries == MaxRetries)
                        {
                            throw;
                        }

                        retries++;
                        Thread.Sleep(5000);
                        continue;
                    }

                    foreach (Process lockingProcess in lockingProcesses)
                    {
                        if (!FileInUse(lockingProcess, filePath))
                        {
                            throw;
                        }
                    }

                    // The program the user just closed may still be releasing the file, so Retry gets the
                    // same pauses again, and the user is asked again as long as the file stays in use.
                    retries = 0;
                }
            }

            progress = (index + 1) * 100 / entries.Count;
            ReportProgress(progress, currentFile);

            Log.WriteLine($"{currentFile} [{progress}%]");
        }
    }

    /// <summary>
    ///     Returns the full path of a zip entry or executable inside the extraction path, or null for a path that leads
    ///     outside it, such as "../../x", "C:\x", "C:x", "\x" or "\\server\share\x".
    /// </summary>
    public string GetDestinationPath(string relativePath)
    {
        if (Path.IsPathRooted(relativePath))
        {
            return null;
        }

        // Same check as ZipFile.ExtractToDirectory in .NET. Ordinal rather than OrdinalIgnoreCase, as Windows
        // folders can be case-sensitive, where "..\APP\x" leads to a sibling of "app" rather than inside it.
        string fullPath = Path.GetFullPath(Path.Combine(ExtractionPath, relativePath));
        return fullPath.StartsWith(ExtractionPath, StringComparison.Ordinal) ? fullPath : null;
    }

    /// <summary>
    ///     Deletes everything inside a directory except the given files and the folders that contain them.
    /// </summary>
    private void ClearDirectory(DirectoryInfo directory, string[] filesToKeep)
    {
        // Case is ignored, unlike in GetDestinationPath, because keeping an extra file is harmless.
        foreach (FileInfo file in directory.GetFiles())
        {
            if (filesToKeep.Contains(file.FullName, StringComparer.OrdinalIgnoreCase))
            {
                continue;
            }

            Log.WriteLine($"Removing a file located at \"{file.FullName}\".");
            ReportProgress(0, string.Format(Resources.Removing, file.FullName));
            TryDelete(file);
        }

        foreach (DirectoryInfo subdirectory in directory.GetDirectories())
        {
            // Recursing into a junction or symbolic link would delete files outside the app folder.
            // DeleteDirectory removes only the link, and the files kept behind it stay in use.
            string prefix = subdirectory.FullName + Path.DirectorySeparatorChar;
            if ((subdirectory.Attributes & FileAttributes.ReparsePoint) == 0 &&
                filesToKeep.Any(file => file.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            {
                ClearDirectory(subdirectory, filesToKeep);
                continue;
            }

            Log.WriteLine($"Removing a directory located at \"{subdirectory.FullName}\" and all its contents.");
            ReportProgress(0, string.Format(Resources.Removing, subdirectory.FullName));
            DeleteDirectory(subdirectory);
        }
    }

    /// <summary>
    ///     Deletes a directory and everything inside it, including read-only files. A junction or symbolic link is
    ///     deleted without touching what it points to.
    /// </summary>
    private void DeleteDirectory(DirectoryInfo directory)
    {
        if ((directory.Attributes & FileAttributes.ReparsePoint) == 0)
        {
            foreach (FileInfo file in directory.GetFiles())
            {
                TryDelete(file);
            }

            foreach (DirectoryInfo subdirectory in directory.GetDirectories())
            {
                DeleteDirectory(subdirectory);
            }
        }

        // A folder that still holds a file in use isn't empty, so it stays behind too.
        TryDelete(directory);
    }

    /// <summary>
    ///     Deletes a file or an empty folder. A file that another program still holds stays behind, and extraction
    ///     replaces it if the update has it.
    /// </summary>
    private void TryDelete(FileSystemInfo entry)
    {
        try
        {
            MakeWritable(entry);
            entry.Delete();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Log.WriteLine($"Couldn't remove \"{entry.FullName}\": {exception.Message}");
        }
    }

    /// <summary>
    ///     Clears the read-only attribute, which stops Windows from replacing or deleting a file or folder. On a
    ///     junction or symbolic link, Windows changes the link itself, not what it points to.
    /// </summary>
    private static void MakeWritable(FileSystemInfo entry)
    {
        if (entry.Exists && (entry.Attributes & FileAttributes.ReadOnly) != 0)
        {
            entry.Attributes &= ~FileAttributes.ReadOnly;
        }
    }
}
