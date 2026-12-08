using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using ZipExtractor.Properties;

namespace ZipExtractor;

public partial class FormMain : Form
{
    private const int MaxRetries = 2;
    private readonly StringBuilder _logBuilder = new();
    private BackgroundWorker _backgroundWorker;

    public FormMain()
    {
        InitializeComponent();
    }

    private void FormMain_Shown(object sender, EventArgs e)
    {
        string zipPath = null;
        string extractionPath = null;
        string currentExe = null;
        string updatedExe = null;
        var clearAppDirectory = false;
        var relaunchUnelevated = false;
        string commandLineArgs = null;

        _logBuilder.AppendLine(DateTime.Now.ToString("F", CultureInfo.InvariantCulture));
        _logBuilder.AppendLine();
        _logBuilder.AppendLine("ZipExtractor started with following command line arguments.");

        string[] args = Environment.GetCommandLineArgs();
        for (var index = 0; index < args.Length; index++)
        {
            _logBuilder.AppendLine($"[{index}] {args[index].ToLowerInvariant()}");
        }

        // Each option skips past its value, so a forwarded application argument such as "--clear" is never
        // read as one of ZipExtractor's own options.
        for (var index = 1; index < args.Length; index++)
        {
            switch (args[index].ToLowerInvariant())
            {
                case "--input":
                    zipPath = ReadValue();
                    break;
                case "--output":
                    extractionPath = ReadValue();
                    break;
                case "--current-exe":
                    currentExe = ReadValue();
                    break;
                case "--updated-exe":
                    updatedExe = ReadValue();
                    break;
                case "--clear":
                    clearAppDirectory = true;
                    break;
                case "--relaunch-unelevated":
                    relaunchUnelevated = true;
                    break;
                case "--args":
                    commandLineArgs = ReadValue();
                    break;
            }

            // An option at the end of the command line has no value, so null is returned instead of reading past it.
            string ReadValue() => ++index < args.Length ? args[index] : null;
        }

        _logBuilder.AppendLine();

        if (string.IsNullOrEmpty(zipPath) || string.IsNullOrEmpty(extractionPath) || string.IsNullOrEmpty(currentExe))
        {
            return;
        }

        // Extract all the files.
        _backgroundWorker = new BackgroundWorker
        {
            WorkerReportsProgress = true,
            WorkerSupportsCancellation = true
        };

        _backgroundWorker.DoWork += (_, eventArgs) =>
        {
            foreach (Process process in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(currentExe)))
            {
                try
                {
                    if (process.MainModule is { FileName: not null } && process.MainModule.FileName.Equals(currentExe))
                    {
                        _logBuilder.AppendLine("Waiting for application process to exit...");

                        _backgroundWorker.ReportProgress(0, Resources.WaitingForAppToExitMessage);
                        process.WaitForExit();
                    }
                }
                catch (Exception exception)
                {
                    Debug.WriteLine(exception.Message);
                }
            }

            _logBuilder.AppendLine("BackgroundWorker started successfully.");

            Invoke(() => { ControlBox = false; });

            // GetDestinationPath needs the full path with a trailing separator. Without the separator, a path
            // like "C:\App.Evil\x" would pass as being inside "C:\App".
            extractionPath = Path.GetFullPath(extractionPath);
            if (!extractionPath.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal))
            {
                extractionPath += Path.DirectorySeparatorChar;
            }

            ZipArchive archive = ZipFile.OpenRead(zipPath);

            ReadOnlyCollection<ZipArchiveEntry> entries = archive.Entries;

            try
            {
                // Resolve every destination before touching the disk, so an archive with an entry that
                // escapes the extraction path is rejected without clearing or partially updating the app.
                var destinationPaths = new string[entries.Count];
                for (var index = 0; index < entries.Count; index++)
                {
                    string entryName = entries[index].FullName;
                    destinationPaths[index] = GetDestinationPath(extractionPath, entryName) ?? throw new InvalidDataException(
                        $"The zip entry \"{entryName}\" would be extracted outside of \"{extractionPath}\", so the update was aborted.");
                }

                var progress = 0;

                if (clearAppDirectory)
                {
                    _logBuilder.AppendLine($"Removing all files and folders from \"{extractionPath}\".");

                    // The update can be downloaded into the app folder, and the zip and ZipExtractor are in use,
                    // so deleting them would stop the update halfway. GetFullPath expands short names like PROGRA~1.
                    ClearDirectory(new DirectoryInfo(extractionPath),
                        [Path.GetFullPath(zipPath), Path.GetFullPath(Application.ExecutablePath)]);
                }

                _logBuilder.AppendLine($"Found total of {entries.Count} files and folders inside the zip file.");

                for (var index = 0; index < entries.Count; index++)
                {
                    if (_backgroundWorker.CancellationPending)
                    {
                        eventArgs.Cancel = true;
                        break;
                    }

                    ZipArchiveEntry entry = entries[index];

                    string currentFile = string.Format(Resources.CurrentFileExtracting, entry.FullName);
                    _backgroundWorker.ReportProgress(progress, currentFile);
                    var retries = 0;
                    var notCopied = true;
                    while (notCopied)
                    {
                        string filePath = destinationPaths[index];
                        try
                        {
                            if (!entry.IsDirectory())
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

                            retries++;
                            if (retries > MaxRetries)
                            {
                                throw;
                            }

                            List<Process> lockingProcesses = null;
                            if (Environment.OSVersion.Version.Major >= 6 && retries >= 2)
                            {
                                try
                                {
                                    lockingProcesses = FileUtil.WhoIsLocking(filePath);
                                }
                                catch (Exception)
                                {
                                    // ignored
                                }
                            }

                            if (lockingProcesses == null)
                            {
                                Thread.Sleep(5000);
                                continue;
                            }

                            foreach (Process lockingProcess in lockingProcesses)
                            {
                                var dialogResult = DialogResult.None;

                                Invoke(() =>
                                {
                                    dialogResult = MessageBox.Show(this,
                                        string.Format(Resources.FileStillInUseMessage,
                                            lockingProcess.ProcessName, filePath),
                                        Resources.FileStillInUseCaption,
                                        MessageBoxButtons.RetryCancel, MessageBoxIcon.Error);
                                });

                                if (dialogResult == DialogResult.Cancel)
                                {
                                    throw;
                                }
                            }
                        }
                    }

                    progress = (index + 1) * 100 / entries.Count;
                    _backgroundWorker.ReportProgress(progress, currentFile);

                    _logBuilder.AppendLine($"{currentFile} [{progress}%]");
                }
            }
            finally
            {
                archive.Dispose();
            }
        };

        _backgroundWorker.ProgressChanged += (_, eventArgs) =>
        {
            progressBar.Value = eventArgs.ProgressPercentage;
            textBoxInformation.Text = eventArgs.UserState?.ToString() ?? string.Empty;
            if (textBoxInformation.Text == null)
            {
                return;
            }

            textBoxInformation.SelectionStart = textBoxInformation.Text.Length;
            textBoxInformation.SelectionLength = 0;
        };

        _backgroundWorker.RunWorkerCompleted += (_, eventArgs) =>
        {
            try
            {
                if (eventArgs.Error != null)
                {
                    throw eventArgs.Error;
                }

                if (eventArgs.Cancelled)
                {
                    return;
                }

                textBoxInformation.Text = @"Finished";
                try
                {
                    // The updated executable can come from the update XML, so like the zip entries, it must be
                    // relative to the extraction path and stay inside it.
                    string executablePath = string.IsNullOrWhiteSpace(updatedExe)
                        ? currentExe
                        : GetDestinationPath(extractionPath, updatedExe) ?? throw new ArgumentException(
                            $"The executable \"{updatedExe}\" must be a relative path inside \"{extractionPath}\", so it wasn't launched.");

                    // If the original application was launched unelevated, the updated executable should
                    // be launched unelevated too. AutoUpdater.NET passes --relaunch-unelevated when it
                    // elevated ZipExtractor from a non-elevated process, so that the updated application
                    // does not inherit ZipExtractor's elevated token.
                    ProcessLauncher.Start(executablePath, commandLineArgs, relaunchUnelevated);

                    _logBuilder.AppendLine("Successfully launched the updated application.");
                }
                catch (Win32Exception exception)
                {
                    if (exception.NativeErrorCode != 1223)
                    {
                        throw;
                    }
                }
            }
            catch (Exception exception)
            {
                _logBuilder.AppendLine();
                _logBuilder.AppendLine(exception.ToString());

                MessageBox.Show(this, exception.Message, exception.GetType().ToString(),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _logBuilder.AppendLine();
                Application.Exit();
            }
        };

        _backgroundWorker.RunWorkerAsync();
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

            _logBuilder.AppendLine($"Removing a file located at \"{file.FullName}\".");
            _backgroundWorker.ReportProgress(0, string.Format(Resources.Removing, file.FullName));
            file.Delete();
        }

        foreach (DirectoryInfo subdirectory in directory.GetDirectories())
        {
            // Recursing into a junction or symbolic link would delete files outside the app folder. Delete(true)
            // removes only the link, and the files kept behind it stay in use.
            string prefix = subdirectory.FullName + Path.DirectorySeparatorChar;
            if ((subdirectory.Attributes & FileAttributes.ReparsePoint) == 0 &&
                filesToKeep.Any(file => file.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)))
            {
                ClearDirectory(subdirectory, filesToKeep);
                continue;
            }

            _logBuilder.AppendLine(
                $"Removing a directory located at \"{subdirectory.FullName}\" and all its contents.");
            _backgroundWorker.ReportProgress(0, string.Format(Resources.Removing, subdirectory.FullName));
            subdirectory.Delete(true);
        }
    }

    /// <summary>
    ///     Returns the full path of a zip entry or executable inside the extraction path, or null for a path that leads
    ///     outside it, such as "../../x", "C:\x", "C:x", "\x" or "\\server\share\x".
    /// </summary>
    private static string GetDestinationPath(string extractionPath, string relativePath)
    {
        if (Path.IsPathRooted(relativePath))
        {
            return null;
        }

        // Same check as ZipFile.ExtractToDirectory in .NET. Ordinal rather than OrdinalIgnoreCase, as Windows
        // folders can be case-sensitive, where "..\APP\x" leads to a sibling of "app" rather than inside it.
        string fullPath = Path.GetFullPath(Path.Combine(extractionPath, relativePath));
        return fullPath.StartsWith(extractionPath, StringComparison.Ordinal) ? fullPath : null;
    }

    private void FormMain_FormClosing(object sender, FormClosingEventArgs e)
    {
        _backgroundWorker?.CancelAsync();

        _logBuilder.AppendLine();
        File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ZipExtractor.log"),
            _logBuilder.ToString());
    }
}