using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mime;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Windows.Forms;
using AutoUpdaterDotNET.Properties;

namespace AutoUpdaterDotNET;

internal partial class DownloadUpdateDialog : Form
{
    private readonly UpdateInfoEventArgs _args;

    private DateTime _startedAt;

    private string _tempFile;

    private MyWebClient _webClient;

    public DownloadUpdateDialog(UpdateInfoEventArgs args)
    {
        InitializeComponent();
        TopMost = AutoUpdater.TopMost;

        if (AutoUpdater.Icon != null)
        {
            Icon = Icon.FromHandle(AutoUpdater.Icon.GetHicon());
        }

        _args = args;

        if (AutoUpdater.Mandatory && AutoUpdater.UpdateMode == Mode.ForcedDownload)
        {
            ControlBox = false;
        }
    }

    private void DownloadUpdateDialogLoad(object sender, EventArgs e)
    {
        // The signature covers the update file only through its checksum, so the download doesn't start without one.
        // CheckUpdate allows a missing one for OpenDownloadPage, but CheckForUpdateEvent handlers can still get here.
        if (!string.IsNullOrEmpty(AutoUpdater.PublicKey) && string.IsNullOrWhiteSpace(_args.CheckSum?.Value))
        {
            MessageBox.Show(this, Resources.ChecksumRequiredMessage, typeof(CryptographicException).ToString(),
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            DialogResult = DialogResult.Cancel;
            FormClosing -= DownloadUpdateDialog_FormClosing;
            Close();
            return;
        }

        var uri = new Uri(_args.DownloadURL);

        _webClient = AutoUpdater.GetWebClient(uri, AutoUpdater.BasicAuthDownload);

        if (string.IsNullOrEmpty(AutoUpdater.DownloadPath))
        {
            _tempFile = Path.GetTempFileName();
        }
        else
        {
            _tempFile = Path.Combine(AutoUpdater.DownloadPath, $"{Guid.NewGuid().ToString()}.tmp");
            if (!Directory.Exists(AutoUpdater.DownloadPath))
            {
                Directory.CreateDirectory(AutoUpdater.DownloadPath);
            }
        }

        _webClient.DownloadProgressChanged += OnDownloadProgressChanged;

        _webClient.DownloadFileCompleted += WebClientOnDownloadFileCompleted;

        _webClient.DownloadFileAsync(uri, _tempFile);
    }

    private void OnDownloadProgressChanged(object sender, DownloadProgressChangedEventArgs e)
    {
        if (_startedAt == default)
        {
            _startedAt = DateTime.Now;
        }
        else
        {
            TimeSpan timeSpan = DateTime.Now - _startedAt;
            var totalSeconds = (long)timeSpan.TotalSeconds;
            if (totalSeconds > 0)
            {
                long bytesPerSecond = e.BytesReceived / totalSeconds;
                labelInformation.Text =
                    string.Format(Resources.DownloadSpeedMessage, BytesToString(bytesPerSecond));
            }
        }

        labelSize.Text = $@"{BytesToString(e.BytesReceived)} / {BytesToString(e.TotalBytesToReceive)}";
        progressBar.Value = e.ProgressPercentage;
    }

    private void WebClientOnDownloadFileCompleted(object sender, AsyncCompletedEventArgs asyncCompletedEventArgs)
    {
        if (asyncCompletedEventArgs.Cancelled)
        {
            return;
        }

        try
        {
            if (asyncCompletedEventArgs.Error != null)
            {
                throw asyncCompletedEventArgs.Error;
            }

            if (_args.CheckSum != null)
            {
                CompareChecksum(_tempFile, _args.CheckSum);
            }

            // Try to parse the content disposition header if it exists.
            ContentDisposition contentDisposition = null;
            if (!string.IsNullOrWhiteSpace(_webClient.ResponseHeaders?["Content-Disposition"]))
            {
                try
                {
                    contentDisposition =
                        new ContentDisposition(_webClient.ResponseHeaders["Content-Disposition"]);
                }
                catch (FormatException)
                {
                    // Ignore content disposition header if it is wrongly formatted.
                    contentDisposition = null;
                }
            }

            // The checksum doesn't cover the Content-Disposition header, so a name like "../../x.exe" could replace any
            // file the user can write. Only the file name part is kept, and names such as ".." are rejected.
            string name = string.IsNullOrEmpty(contentDisposition?.FileName)
                ? _webClient.ResponseUri.LocalPath
                : contentDisposition.FileName;

            // .NET Framework's Path.GetFileName throws for characters like "<" or "|", so such names are rejected first.
            string fileName = name.IndexOfAny(Path.GetInvalidPathChars()) < 0 ? Path.GetFileName(name) : null;

            if (string.IsNullOrEmpty(fileName?.Trim('.', ' ')) ||
                fileName.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                throw new WebException(Resources.UnableToDetermineFilenameMessage);
            }

            string tempPath =
                Path.Combine(
                    string.IsNullOrEmpty(AutoUpdater.DownloadPath)
                        ? Path.GetTempPath()
                        : AutoUpdater.DownloadPath,
                    fileName);

            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }

            File.Move(_tempFile, tempPath);

            string installerArgs = null;
            if (!string.IsNullOrEmpty(_args.InstallerArgs))
            {
                installerArgs = _args.InstallerArgs.Replace("%path%",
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

                File.WriteAllBytes(installerPath, Resources.ZipExtractor);

                string currentExe = Process.GetCurrentProcess().MainModule?.FileName;
                string updatedExe = _args.ExecutablePath;
                string extractionPath = Path.GetDirectoryName(currentExe);

                if (string.IsNullOrWhiteSpace(updatedExe) &&
                    !string.IsNullOrWhiteSpace(AutoUpdater.ExecutablePath))
                {
                    updatedExe = AutoUpdater.ExecutablePath;
                }

                if (!string.IsNullOrWhiteSpace(AutoUpdater.InstallationPath) &&
                    Directory.Exists(AutoUpdater.InstallationPath))
                {
                    extractionPath = AutoUpdater.InstallationPath;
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

                if (AutoUpdater.ClearAppDirectory)
                {
                    arguments.Add("--clear");
                }

                // When the running application is not elevated but ZipExtractor will be elevated
                // (because RunUpdateAsAdmin is enabled), ask ZipExtractor to relaunch the updated
                // application unelevated so it does not inherit ZipExtractor's elevated token.
                if (AutoUpdater.RunUpdateAsAdmin && !IsRunningElevated())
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
                processStartInfo = new ProcessStartInfo
                {
                    FileName = "msiexec",
                    Arguments = $"/i \"{tempPath}\""
                };

                if (!string.IsNullOrEmpty(installerArgs))
                {
                    processStartInfo.Arguments += $" {installerArgs}";
                }
            }

            if (AutoUpdater.RunUpdateAsAdmin)
            {
                processStartInfo.Verb = "runas";
            }

            try
            {
                Process.Start(processStartInfo);
            }
            catch (Win32Exception exception)
            {
                if (exception.NativeErrorCode == 1223)
                {
                    _webClient = null;
                }
                else
                {
                    throw;
                }
            }
        }
        catch (Exception e)
        {
            MessageBox.Show(this, e.Message, e.GetType().ToString(), MessageBoxButtons.OK, MessageBoxIcon.Error);
            _webClient = null;
        }
        finally
        {
            DialogResult = _webClient == null ? DialogResult.Cancel : DialogResult.OK;
            FormClosing -= DownloadUpdateDialog_FormClosing;
            Close();
        }
    }

    private static bool IsRunningElevated()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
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

    private static void CompareChecksum(string fileName, CheckSum checksum)
    {
        // An indented XML file can put the checksum on its own line.
        string expectedChecksum = checksum.Value?.Trim() ?? string.Empty;

        // Each algorithm gives a checksum of a different length, so the length picks one when the XML names none.
        // Older MD5 checksums keep working that way, and any other length uses SHA256.
        string algorithm = string.IsNullOrEmpty(checksum.HashingAlgorithm)
            ? expectedChecksum.Length switch
            {
                32 => "MD5",
                40 => "SHA1",
                96 => "SHA384",
                128 => "SHA512",
                _ => "SHA256"
            }
            : checksum.HashingAlgorithm;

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
        if (AutoUpdater.Mandatory && AutoUpdater.UpdateMode == Mode.ForcedDownload)
        {
            AutoUpdater.Exit();
            return;
        }

        if (_webClient is not { IsBusy: true })
        {
            return;
        }

        _webClient.CancelAsync();
        DialogResult = DialogResult.Cancel;
    }
}