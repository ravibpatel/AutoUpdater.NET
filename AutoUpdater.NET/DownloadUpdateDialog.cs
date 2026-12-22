using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mime;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;
using AutoUpdaterDotNET.Properties;

namespace AutoUpdaterDotNET;

internal partial class DownloadUpdateDialog : Form
{
    private readonly UpdateInfoEventArgs _args;

    private readonly CancellationTokenSource _cancellation = new();

    private readonly AutoUpdaterBuilder _settings;

    private Downloader _downloader;

    private DateTime _startedAt;

    private string _tempFile;

    public DownloadUpdateDialog(UpdateInfoEventArgs args)
    {
        InitializeComponent();
        _args = args;
        // The builder sets Settings before it opens the dialog.
        _settings = args.Settings!;
        TopMost = _settings.TopMost;

        if (_settings.Icon != null)
        {
            Icon = Utils.CreateIcon(_settings.Icon);
        }

        if (_settings.Mandatory == Mode.ForcedDownload)
        {
            ControlBox = false;
        }
    }

    private async void DownloadUpdateDialogLoad(object sender, EventArgs e)
    {
        // The download doesn't start without a checksum, because the signature covers the update file only through it.
        // CheckUpdate allows no checksum for OpenDownloadPage, but an OnCheckForUpdate handler can still download.
        if (!string.IsNullOrEmpty(_settings.PublicKey) && string.IsNullOrWhiteSpace(_args.CheckSum?.Value))
        {
            MessageBox.Show(this, Resources.ChecksumRequiredMessage, typeof(CryptographicException).ToString(),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            DialogResult = DialogResult.Cancel;
            FormClosing -= DownloadUpdateDialog_FormClosing;
            Close();
            return;
        }

        Exception error = null;

        // A bad URL or a full temp folder is reported like a failed download, which also closes the dialog.
        try
        {
            var uri = new Uri(_args.DownloadURL);

            if (string.IsNullOrEmpty(_settings.DownloadPath))
            {
                _tempFile = Path.GetTempFileName();
            }
            else
            {
                _tempFile = Path.Combine(_settings.DownloadPath, $"{Guid.NewGuid().ToString()}.tmp");
                if (!Directory.Exists(_settings.DownloadPath))
                {
                    Directory.CreateDirectory(_settings.DownloadPath);
                }
            }

            _downloader = new Downloader(_settings, _settings.DownloadAuthentication);

            var progress = new Progress<(long BytesReceived, long TotalBytes)>(OnDownloadProgressChanged);
            await _downloader.DownloadFileAsync(uri, _tempFile, progress, _cancellation.Token);
        }
        catch (Exception exception)
        {
            error = exception;
        }

        // Closing the dialog cancels the download, which leaves nothing to install.
        if (!_cancellation.IsCancellationRequested)
        {
            OnDownloadCompleted(error);
        }

        // OnDownloadCompleted moves the file it installs, so only a cancelled, failed or rejected download is left here.
        // The temp file is null when creating it failed.
        if (_tempFile != null)
        {
            DeleteFile(_tempFile);
        }
    }

    private static void DeleteFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // The file stays behind if another program, such as a virus scanner, still has it open.
        }
    }

    private void OnDownloadProgressChanged((long BytesReceived, long TotalBytes) progress)
    {
        // Reports posted before the user closed the dialog can still arrive after it.
        if (_cancellation.IsCancellationRequested)
        {
            return;
        }

        if (_startedAt == default)
        {
            _startedAt = DateTime.Now;
        }
        else
        {
            TimeSpan timeSpan = DateTime.Now - _startedAt;
            var totalSeconds = (long) timeSpan.TotalSeconds;
            if (totalSeconds > 0)
            {
                long bytesPerSecond = progress.BytesReceived / totalSeconds;
                labelInformation.Text =
                    string.Format(Resources.DownloadSpeedMessage, BytesToString(bytesPerSecond));
            }
        }

        if (progress.TotalBytes > 0)
        {
            labelSize.Text = $@"{BytesToString(progress.BytesReceived)} / {BytesToString(progress.TotalBytes)}";
            // A server that reports the wrong size could push the percentage past the progress bar's maximum.
            progressBar.Value = (int) Math.Min(100, progress.BytesReceived * 100 / progress.TotalBytes);
        }
        else
        {
            // The size is unknown for a chunked HTTP response or an FTP server without SIZE support.
            labelSize.Text = BytesToString(progress.BytesReceived);
            progressBar.Style = ProgressBarStyle.Marquee;
        }
    }

    private void OnDownloadCompleted(Exception error)
    {
        var succeeded = false;
        var filesToDelete = new List<string>();

        try
        {
            if (error != null)
            {
                throw error;
            }

            // An empty checksum counts as none, as it does in CheckUpdate.
            if (!string.IsNullOrWhiteSpace(_args.CheckSum?.Value))
            {
                CompareChecksum(_tempFile, _args.CheckSum);
            }

            string tempPath =
                Path.Combine(
                    string.IsNullOrEmpty(_settings.DownloadPath)
                        ? Path.GetTempPath()
                        : _settings.DownloadPath,
                    GetFileName(_downloader.ContentDisposition, _downloader.ResponseUri));

            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }

            File.Move(_tempFile, tempPath);
            filesToDelete.Add(tempPath);

            // An indented XML file can put the arguments on their own line.
            string installerArgs = _args.InstallerArgs?.Trim();
            if (!string.IsNullOrEmpty(installerArgs))
            {
                installerArgs = installerArgs.Replace("%path%",
                    Path.GetDirectoryName(Process.GetCurrentProcess().MainModule?.FileName));
            }

            var processStartInfo = new ProcessStartInfo
            {
                FileName = tempPath,
                UseShellExecute = true,
                Arguments = installerArgs ?? string.Empty
            };

            string extension = Path.GetExtension(tempPath);
            if (extension.Equals(".zip", StringComparison.OrdinalIgnoreCase))
            {
                string installerPath =
                    Path.Combine(Path.GetDirectoryName(tempPath) ?? throw new InvalidOperationException(),
                        "ZipExtractor.exe");

                filesToDelete.Add(installerPath);
                File.WriteAllBytes(installerPath, Resources.ZipExtractor);

                string currentExe = Process.GetCurrentProcess().MainModule?.FileName;
                // An indented XML file can put the executable on its own line.
                string updatedExe = _args.ExecutablePath?.Trim();
                string extractionPath = Path.GetDirectoryName(currentExe);

                if (string.IsNullOrWhiteSpace(updatedExe) &&
                    !string.IsNullOrWhiteSpace(_settings.ExecutablePath))
                {
                    updatedExe = _settings.ExecutablePath;
                }

                if (!string.IsNullOrWhiteSpace(_settings.InstallationPath) &&
                    Directory.Exists(_settings.InstallationPath))
                {
                    extractionPath = _settings.InstallationPath;
                }

                processStartInfo = new ProcessStartInfo
                {
                    FileName = installerPath,
                    UseShellExecute = true
                };

                var arguments = new Collection<string>
                {
                    "--input",
                    tempPath,
                    "--output",
                    extractionPath,
                    "--current-exe",
                    currentExe
                };

                if (!string.IsNullOrWhiteSpace(updatedExe))
                {
                    arguments.Add("--updated-exe");
                    arguments.Add(updatedExe);
                }

                if (_settings.ClearAppDirectory)
                {
                    arguments.Add("--clear");
                }

                // When the running application is not elevated but ZipExtractor will be elevated
                // (because RunUpdateAsAdmin is enabled), ask ZipExtractor to relaunch the updated
                // application unelevated so it does not inherit ZipExtractor's elevated token.
                if (_settings.RunUpdateAsAdmin && !IsRunningElevated())
                {
                    arguments.Add("--relaunch-unelevated");
                }

                string[] args = Environment.GetCommandLineArgs();
                if (args.Length > 1)
                {
                    arguments.Add("--args");
                    // Escaped like ZipExtractor's own arguments, so that arguments containing quotes or ending with
                    // a backslash reach the updated application unchanged.
                    arguments.Add(Utils.BuildArguments(new Collection<string>(args.Skip(1).ToList())));
                }

                processStartInfo.Arguments = Utils.BuildArguments(arguments);
            }
            else if (extension.Equals(".msi", StringComparison.OrdinalIgnoreCase))
            {
                // .NET Core defaults UseShellExecute to false, which ignores the runas verb below. The full path keeps
                // the shell from running a msiexec.exe in the current folder as administrator.
                processStartInfo = new ProcessStartInfo
                {
                    FileName = Path.Combine(Environment.SystemDirectory, "msiexec.exe"),
                    Arguments = $"/i \"{tempPath}\"",
                    UseShellExecute = true
                };

                if (!string.IsNullOrEmpty(installerArgs))
                {
                    processStartInfo.Arguments += $" {installerArgs}";
                }
            }

            if (_settings.RunUpdateAsAdmin)
            {
                processStartInfo.Verb = "runas";
            }

            try
            {
                Process.Start(processStartInfo);
                succeeded = true;
            }
            catch (Win32Exception exception) when (exception.NativeErrorCode == 1223)
            {
                // The user declined the UAC prompt.
            }
        }
        catch (Exception e)
        {
            MessageBox.Show(this, e.Message, e.GetType().ToString(), MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            if (succeeded)
            {
                DialogResult = DialogResult.OK;
            }
            else
            {
                // Nothing runs the update if the launch failed, for example because the user declined the UAC prompt.
                filesToDelete.ForEach(DeleteFile);
                DialogResult = DialogResult.Cancel;
            }

            FormClosing -= DownloadUpdateDialog_FormClosing;
            Close();
        }
    }

    /// <summary>
    ///     Returns the file name of the update from the Content-Disposition header, or from the URL when the header
    ///     doesn't give one.
    /// </summary>
    internal static string GetFileName(string contentDispositionHeader, Uri responseUri)
    {
        // Try to parse the content disposition header if it exists.
        ContentDisposition contentDisposition = null;
        if (!string.IsNullOrWhiteSpace(contentDispositionHeader))
        {
            try
            {
                contentDisposition = new ContentDisposition(contentDispositionHeader);
            }
            catch (Exception exception) when (exception is FormatException or IndexOutOfRangeException
                                                  or ArgumentException)
            {
                // Ignore a wrongly formatted header. .NET throws IndexOutOfRangeException for a parameter without
                // a value, such as "attachment; filename", and ArgumentException for a repeated parameter.
                contentDisposition = null;
            }
        }

        // The checksum doesn't cover the Content-Disposition header, so a name like "../../x.exe" could replace any
        // file the user can write. Only the file name part is kept, and names such as ".." are rejected.
        string name = string.IsNullOrEmpty(contentDisposition?.FileName)
            ? responseUri.LocalPath
            : contentDisposition.FileName;

        // .NET Framework's Path.GetFileName throws for characters like "<" or "|", so such names are rejected first.
        string fileName = name.IndexOfAny(Path.GetInvalidPathChars()) < 0 ? Path.GetFileName(name) : null;

        if (string.IsNullOrEmpty(fileName?.Trim('.', ' ')) ||
            fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
        {
            throw new WebException(Resources.UnableToDetermineFilenameMessage);
        }

        return fileName;
    }

    private static bool IsRunningElevated()
    {
        try
        {
            using WindowsIdentity identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static string BytesToString(long byteCount)
    {
        string[] suf = ["B", "KB", "MB", "GB", "TB", "PB", "EB"];
        if (byteCount == 0)
        {
            return "0" + suf[0];
        }

        long bytes = Math.Abs(byteCount);
        var place = Convert.ToInt32(Math.Floor(Math.Log(bytes, 1024)));
        double num = Math.Round(bytes / Math.Pow(1024, place), 1);
        return $"{(Math.Sign(byteCount) * num).ToString(CultureInfo.InvariantCulture)} {suf[place]}";
    }

    internal static void CompareChecksum(string fileName, CheckSum checksum)
    {
        // An indented XML file can put the checksum on its own line.
        string expectedChecksum = checksum.Value?.Trim() ?? string.Empty;

        // Each algorithm gives a checksum of a different length, so the length picks one when the XML names none.
        // Older MD5 checksums keep working that way, and any other length uses SHA256.
        string algorithm = string.IsNullOrWhiteSpace(checksum.HashingAlgorithm)
            ? expectedChecksum.Length switch
            {
                32 => "MD5",
                40 => "SHA1",
                96 => "SHA384",
                128 => "SHA512",
                _ => "SHA256"
            }
            : checksum.HashingAlgorithm.Trim().ToUpperInvariant();

        using HashAlgorithm hashAlgorithm = algorithm switch
        {
            "MD5" => MD5.Create(),
            "SHA1" => SHA1.Create(),
            "SHA256" => SHA256.Create(),
            "SHA384" => SHA384.Create(),
            "SHA512" => SHA512.Create(),
            _ => throw new NotSupportedException(Resources.HashAlgorithmNotSupportedMessage)
        };

        using FileStream stream = File.OpenRead(fileName);

        byte[] hash = hashAlgorithm.ComputeHash(stream);
        string fileChecksum = BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();

        if (fileChecksum.Equals(expectedChecksum, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        throw new Exception(Resources.FileIntegrityCheckFailedMessage);
    }

    private void DownloadUpdateDialog_FormClosing(object sender, FormClosingEventArgs e)
    {
        // The download is still running here, because the dialog stops handling FormClosing before it closes itself.
        _cancellation.Cancel();
        DialogResult = DialogResult.Cancel;

        // The app can exit before the cancelled download stops, so the partial file is deleted here. Windows removes
        // the file once the download closes it. The temp file is null when creating it failed.
        if (_tempFile != null)
        {
            DeleteFile(_tempFile);
        }
    }
}