using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using ZipExtractor.Properties;

namespace ZipExtractor;

public partial class FormMain : Form
{
    private readonly CancellationTokenSource _cancellation = new();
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
            string ReadValue()
            {
                return ++index < args.Length ? args[index] : null;
            }
        }

        _logBuilder.AppendLine();

        if (string.IsNullOrEmpty(zipPath) || string.IsNullOrEmpty(extractionPath) || string.IsNullOrEmpty(currentExe))
        {
            return;
        }

        // Extract all the files.
        UpdateExtractor extractor = null;

        _backgroundWorker = new BackgroundWorker
        {
            WorkerReportsProgress = true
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

            extractor = new UpdateExtractor(zipPath, extractionPath)
            {
                Log = new StringWriter(_logBuilder),
                ReportProgress = _backgroundWorker.ReportProgress,
                FileInUse = AskToRetry
            };
            extractor.Extract(clearAppDirectory, _cancellation.Token);
            eventArgs.Cancel = _cancellation.IsCancellationRequested;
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

                // Each update downloads a new zip, so this one isn't needed once it's extracted.
                try
                {
                    File.Delete(zipPath);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    _logBuilder.AppendLine($"Couldn't remove the zip file: {exception.Message}");
                }

                try
                {
                    // The updated executable can come from the update XML, so like the zip entries, it must be
                    // relative to the extraction path and stay inside it.
                    string executablePath = string.IsNullOrWhiteSpace(updatedExe)
                        ? currentExe
                        : extractor.GetDestinationPath(updatedExe) ?? throw new ArgumentException(
                            $"The executable \"{updatedExe}\" must be a relative path inside \"{extractor.ExtractionPath}\", so it wasn't launched.");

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
    ///     Asks whether to retry a file that another program holds. UpdateExtractor calls this on the worker's thread.
    /// </summary>
    private bool AskToRetry(Process lockingProcess, string filePath)
    {
        var dialogResult = DialogResult.None;

        Invoke(() =>
        {
            dialogResult = MessageBox.Show(this,
                string.Format(Resources.FileStillInUseMessage, lockingProcess.ProcessName, filePath),
                Resources.FileStillInUseCaption,
                MessageBoxButtons.RetryCancel, MessageBoxIcon.Error);
        });

        return dialogResult == DialogResult.Retry;
    }

    private void FormMain_FormClosing(object sender, FormClosingEventArgs e)
    {
        // Alt+F4 still closes a form that has no control box. Closing ZipExtractor during extraction
        // would leave the app half updated.
        if (e.CloseReason == CloseReason.UserClosing && !ControlBox)
        {
            e.Cancel = true;
            return;
        }

        _cancellation.Cancel();

        _logBuilder.AppendLine();
        File.AppendAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ZipExtractor.log"),
            _logBuilder.ToString());
    }
}