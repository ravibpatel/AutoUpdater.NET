using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Serialization;
using AutoUpdaterDotNET.Properties;
using Timer = System.Timers.Timer;
using WinFormsMethodInvoker = System.Windows.Forms.MethodInvoker;

namespace AutoUpdaterDotNET;

/// <summary>
///     Sets the options of an update check and starts it. Get one from AutoUpdater.Create.
/// </summary>
public sealed partial class AutoUpdaterBuilder
{
    // Only one check runs at a time, whichever builder starts it, and no builder can start one while a reminder waits.
    private static readonly object StartLock = new();
    private static bool _isWinFormsApplication;
    private static Timer _remindLaterTimer;
    internal static bool Running;

    internal AutoUpdaterBuilder()
    {
    }

    // Start sets these for each check. Update information made without a check uses the entry assembly.
    internal Uri BaseUri { get; set; }

    internal Assembly MainAssembly
    {
        get => field ??= Assembly.GetEntryAssembly();
        set;
    }

    /// <summary>
    ///     Checks for an update and returns when the check is done and any dialog it opened is closed.
    ///     The app doesn't respond while the AppCast file downloads, so await StartAsync instead where you can.
    /// </summary>
    /// <param name="assembly">Assembly to use for version checking. Without it, the entry assembly is used.</param>
    public void Start(Assembly assembly = null)
    {
        // A synchronous check never awaits, so blocking the UI thread on it can't deadlock.
        ((AutoUpdaterBuilder) MemberwiseClone()).CheckAsync(assembly, true).GetAwaiter().GetResult();
    }

    /// <summary>
    ///     Checks like Start, but the app keeps responding while the AppCast file downloads. Completes when the check is
    ///     done and any dialog it opened is closed. Await it, as blocking the UI thread on it would deadlock.
    /// </summary>
    /// <param name="assembly">Assembly to use for version checking. Without it, the entry assembly is used.</param>
    /// <returns>A task that completes at once when another check is running or a reminder is waiting.</returns>
    public Task StartAsync(Assembly assembly = null)
    {
        // Each check changes its own copy, so a mandatory AppCast file doesn't make the next check mandatory too.
        return ((AutoUpdaterBuilder) MemberwiseClone()).CheckAsync(assembly, false);
    }

    private async Task CheckAsync(Assembly assembly, bool synchronous)
    {
#if NETFRAMEWORK
        // This setting applies to the whole app, so TLS 1.2 is only added where it's off, as on Windows 7.
        // .NET Core's HttpClient ignores this setting, so Downloader adds TLS 1.2 for Windows 7 itself.
        try
        {
            SecurityProtocolType protocols = ServicePointManager.SecurityProtocol;
            if (protocols == SecurityProtocolType.SystemDefault)
            {
                if (Environment.OSVersion.Version < new Version(6, 2))
                {
                    ServicePointManager.SecurityProtocol = (SecurityProtocolType) 192 |
                                                           (SecurityProtocolType) 768 | (SecurityProtocolType) 3072;
                }
            }
            else
            {
                ServicePointManager.SecurityProtocol = protocols | SecurityProtocolType.Tls12;
            }
        }
        catch (NotSupportedException)
        {
        }
#endif

        // Two checks started on different threads at the same moment must not both get past this.
        lock (StartLock)
        {
            if (Mandatory != null && _remindLaterTimer != null)
            {
                _remindLaterTimer.Stop();
                _remindLaterTimer.Close();
                _remindLaterTimer = null;
            }

            if (Running || _remindLaterTimer != null)
            {
                return;
            }

            Running = true;
        }

        _isWinFormsApplication = Application.MessageLoop;

        if (!_isWinFormsApplication)
        {
            Application.EnableVisualStyles();
        }

        MainAssembly = assembly;

        var exiting = false;

        try
        {
            // Start checks on the caller's thread and StartAsync on the thread pool.
            // The dialog opens on the caller's thread, as with BackgroundWorker.
            object result = synchronous
                ? CheckUpdate()
                : await Task.Run(CheckUpdate);

            exiting = StartUpdate(result);
        }
        catch (Exception exception)
        {
            ShowError(exception);
        }
        finally
        {
            // After a forced download the app is closing, so no other check may start.
            Running = exiting;
        }
    }

    private object CheckUpdate()
    {
        UpdateInfoEventArgs args;
        string xml = null;

        if (AppCastUrl != null)
        {
            BaseUri = new Uri(AppCastUrl);
            xml = ReadAppCast(BaseUri);
        }
        else if (!string.IsNullOrEmpty(PublicKey))
        {
            // The signature can only be checked on a file downloaded from the AppCast URL.
            throw new InvalidOperationException(Resources.AppCastUrlRequiredMessage);
        }

        if (ParseUpdateInfoEvent == null)
        {
            if (string.IsNullOrEmpty(xml))
            {
                throw new Exception(Resources.ParseUpdateInfoRequiredMessage);
            }

            var xmlSerializer = new XmlSerializer(typeof(UpdateInfoEventArgs));
            var xmlTextReader = new XmlTextReader(new StringReader(xml)) { XmlResolver = null };
            args = (UpdateInfoEventArgs) xmlSerializer.Deserialize(xmlTextReader);
        }
        else
        {
            var parseArgs = new ParseUpdateInfoEventArgs(xml);
            ParseUpdateInfoEvent(parseArgs);
            args = parseArgs.UpdateInfo;
        }

        // The dialogs read the settings of this check from the update information, and relative URLs need its BaseUri.
        args?.Settings = this;

        if (string.IsNullOrEmpty(args?.CurrentVersion) || string.IsNullOrEmpty(args.DownloadURL))
        {
            throw new MissingFieldException(Resources.UpdateInfoIncompleteMessage);
        }

        args.InstalledVersion = InstalledVersion ?? MainAssembly.GetName().Version;
        args.IsUpdateAvailable = new Version(args.CurrentVersion) > args.InstalledVersion;

        if (Mandatory == null)
        {
            if (string.IsNullOrEmpty(args.Mandatory.MinimumVersion) ||
                args.InstalledVersion < new Version(args.Mandatory.MinimumVersion))
            {
                Mandatory = args.Mandatory.Value ? args.Mandatory.UpdateMode : null;
            }
        }

        // The signature covers the update file only through its checksum, so the checksum may only be missing when the
        // download page opens instead. Mode.ForcedDownload ignores OpenDownloadPage and downloads the update anyway.
        bool downloadsUpdate = !OpenDownloadPage || Mandatory == Mode.ForcedDownload;
        if (!string.IsNullOrEmpty(PublicKey) && downloadsUpdate &&
            string.IsNullOrWhiteSpace(args.CheckSum?.Value))
        {
            throw new CryptographicException(Resources.ChecksumRequiredMessage);
        }

        if (Mandatory != null)
        {
            ShowRemindLaterButton = false;
            ShowSkipButton = false;
        }
        else
        {
            // Read the user's earlier Skip and Remind Later choices from the storage.
            Version skippedVersion = Storage.GetSkippedVersion();
            if (skippedVersion != null)
            {
                var currentVersion = new Version(args.CurrentVersion);
                if (currentVersion <= skippedVersion)
                {
                    return null;
                }

                if (currentVersion > skippedVersion)
                {
                    // Update the persisted state. It no longer makes sense to have this flag set as we are working on a newer application version.
                    Storage.SetSkippedVersion(null);
                }
            }

            DateTime? remindLaterAt = Storage.GetRemindLater();
            if (remindLaterAt == null)
            {
                return args;
            }

            int compareResult = DateTime.Compare(DateTime.Now, remindLaterAt.Value);

            if (compareResult < 0)
            {
                return remindLaterAt.Value;
            }
        }

        return args;
    }

    private string ReadAppCast(Uri uri)
    {
        var downloader = new Downloader(this, AppCastAuthentication);
        byte[] data = downloader.DownloadData(uri);

        Encoding encoding;

        if (string.IsNullOrEmpty(PublicKey))
        {
            // Encoding.Default is what WebClient used when the server sent no charset.
            // It's the ANSI code page on .NET Framework and UTF-8 on .NET Core.
            encoding = downloader.Encoding ?? AppCastEncoding.Detect(data) ?? Encoding.Default;
        }
        else if (AppCastSignature.Verify(data, PublicKey, out byte[] signedContent))
        {
            // Only the signed content is read, so nothing added to the file can change the update information.
            // The response's charset isn't signed, so a signed AppCast is always read as UTF-8.
            data = signedContent;
            encoding = Encoding.UTF8;
        }
        else
        {
            throw new CryptographicException(Resources.AppCastSignatureInvalidMessage);
        }

        // A byte order mark wins over the encoding chosen above.
        using var reader = new StreamReader(new MemoryStream(data), encoding, true);
        return reader.ReadToEnd();
    }

    // Returns true when the app exits after a forced download.
    private bool StartUpdate(object result)
    {
        if (result is DateTime time)
        {
            SetTimer(time);
        }
        else
        {
            if (result is not UpdateInfoEventArgs args)
            {
                return false;
            }

            if (CheckForUpdateEvent != null)
            {
                CheckForUpdateEvent(args);
            }
            else
            {
                if (args.IsUpdateAvailable)
                {
                    if (Mandatory == Mode.ForcedDownload)
                    {
                        DownloadUpdate(args);
                        Exit();
                        return true;
                    }

                    if (Thread.CurrentThread.GetApartmentState().Equals(ApartmentState.STA))
                    {
                        ShowUpdateDialog(args);
                    }
                    else
                    {
                        var thread = new Thread(new ThreadStart(delegate { ShowUpdateDialog(args); }))
                        {
                            CurrentCulture = CultureInfo.CurrentCulture,
                            CurrentUICulture = CultureInfo.CurrentUICulture
                        };
                        thread.SetApartmentState(ApartmentState.STA);
                        thread.Start();
                        thread.Join();
                    }

                    return false;
                }

                if (ReportErrors)
                {
                    MessageBox.Show(Owner,
                        Resources.UpdateUnavailableMessage,
                        Resources.UpdateUnavailableCaption,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        return false;
    }

    private void ShowError(Exception exception)
    {
        if (CheckForUpdateEvent != null)
        {
            CheckForUpdateEvent(new UpdateInfoEventArgs { Error = exception });
        }
        else
        {
            if (ReportErrors)
            {
                if (exception is WebException)
                {
                    MessageBox.Show(Owner,
                        Resources.UpdateCheckFailedMessage,
                        Resources.UpdateCheckFailedCaption,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    MessageBox.Show(Owner,
                        exception.Message,
                        exception.GetType().ToString(),
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }
    }

    /// <summary>
    ///     Detects and exits all instances of a running assembly, including current.
    /// </summary>
    private void Exit()
    {
        var currentProcess = Process.GetCurrentProcess();
        foreach (Process process in Process.GetProcessesByName(currentProcess.ProcessName))
        {
            try
            {
                string processPath = process.MainModule?.FileName;

                // Get all instances of assembly except current
                if (process.Id == currentProcess.Id || currentProcess.MainModule?.FileName != processPath)
                {
                    continue;
                }

                if (process.CloseMainWindow())
                {
                    process.WaitForExit((int) TimeSpan.FromSeconds(10)
                        .TotalMilliseconds); // Give some time to process message
                }

                if (process.HasExited)
                {
                    continue;
                }

                process.Kill(); //TODO: Show UI message asking user to close program himself instead of silently killing it
            }
            catch (Exception)
            {
                // ignored
            }
        }

        if (ApplicationExitEvent != null)
        {
            ApplicationExitEvent();
        }
        else
        {
            if (_isWinFormsApplication)
            {
                WinFormsMethodInvoker methodInvoker = Application.Exit;
                methodInvoker.Invoke();
            }
            else if (System.Windows.Application.Current != null)
            {
                System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() =>
                    System.Windows.Application.Current.Shutdown()));
            }
            else
            {
                Environment.Exit(0);
            }
        }
    }

    internal void SetTimer(DateTime remindLater)
    {
        TimeSpan timeSpan = remindLater - DateTime.Now;

        SynchronizationContext context = SynchronizationContext.Current;

        // A new reminder replaces the one that is waiting, so the update isn't shown at the earlier time too.
        _remindLaterTimer?.Stop();
        _remindLaterTimer?.Close();

        // The timer can't wait longer than about 24.8 days, so a later reminder waits in several rounds.
        _remindLaterTimer = new Timer
        {
            Interval = Math.Min(int.MaxValue, Math.Max(1, timeSpan.TotalMilliseconds)),
            AutoReset = false
        };

        _remindLaterTimer.Elapsed += delegate
        {
            _remindLaterTimer = null;
            if (context != null)
            {
                try
                {
                    context.Send(_ => StartWhenDue(), null);
                }
                catch (InvalidAsynchronousStateException)
                {
                    StartWhenDue();
                }
            }
            else
            {
                StartWhenDue();
            }
        };

        _remindLaterTimer.Start();

        void StartWhenDue()
        {
            if (remindLater > DateTime.Now)
            {
                SetTimer(remindLater);
            }
            else
            {
                // Nothing waits for a reminder, so it always checks in the background.
                _ = StartAsync(MainAssembly);
            }
        }
    }

    /// <summary>
    ///     Opens the download dialog, which downloads the update and starts the installer when the download completes.
    ///     Update information from a check uses that check's options, and information the app made itself uses this
    ///     builder's options.
    /// </summary>
    /// <param name="args">The update information, from OnCheckForUpdate or made by the app.</param>
    /// <returns>True when the installer started, so the app should exit to let it run.</returns>
    public bool DownloadUpdate(UpdateInfoEventArgs args)
    {
        // A copy keeps the defaults read for this update, such as the title, out of this builder's later checks.
        AutoUpdaterBuilder settings = args.Settings ??= (AutoUpdaterBuilder) MemberwiseClone();

        using var downloadDialog = new DownloadUpdateDialog(args);

        try
        {
            return downloadDialog.ShowDialog(settings.Owner).Equals(DialogResult.OK);
        }
        catch (TargetInvocationException)
        {
            // ignored
        }

        return false;
    }

    /// <summary>
    ///     Shows the standard update dialog. Update information from a check uses that check's options, and
    ///     information the app made itself uses this builder's options.
    /// </summary>
    /// <param name="args">The update information, from OnCheckForUpdate or made by the app.</param>
    public void ShowUpdateDialog(UpdateInfoEventArgs args)
    {
        // A copy keeps the defaults read for this update, such as the title, out of this builder's later checks.
        AutoUpdaterBuilder settings = args.Settings ??= (AutoUpdaterBuilder) MemberwiseClone();

        using var updateDialog = new UpdateDialog(args);

        if (settings.UpdateDialogSize.HasValue)
        {
            updateDialog.Size = settings.UpdateDialogSize.Value;
        }

        DialogResult result = updateDialog.ShowDialog(settings.Owner);

        // A forced update exits when the user closes the form, but not when the download page failed to open.
        if (result == DialogResult.OK || (settings.Mandatory == Mode.Forced && result == DialogResult.Cancel))
        {
            settings.Exit();
        }
    }
}