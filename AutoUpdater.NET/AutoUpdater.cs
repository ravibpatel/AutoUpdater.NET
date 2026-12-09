using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Serialization;
using AutoUpdaterDotNET.Properties;
using Application = System.Windows.Forms.Application;
using MessageBox = System.Windows.Forms.MessageBox;
using Size = System.Drawing.Size;
using Timer = System.Timers.Timer;
using WinFormsMethodInvoker = System.Windows.Forms.MethodInvoker;

namespace AutoUpdaterDotNET;

/// <summary>
///     Enum representing remind later time span.
/// </summary>
public enum RemindLaterFormat
{
    /// <summary>
    ///     Represents the time span in minutes.
    /// </summary>
    Minutes,

    /// <summary>
    ///     Represents the time span in hours.
    /// </summary>
    Hours,

    /// <summary>
    ///     Represents the time span in days.
    /// </summary>
    Days
}

/// <summary>
///     Enum representing the effect of the Mandatory flag.
/// </summary>
public enum Mode
{
    /// <summary>
    ///     In this mode, it ignores Remind Later and Skip values set previously and hide both buttons.
    /// </summary>
    [XmlEnum("0")] Normal,

    /// <summary>
    ///     In this mode, it won't show the close button in addition to Normal mode behavior.
    /// </summary>
    [XmlEnum("1")] Forced,

    /// <summary>
    ///     In this mode, it will start downloading and applying update without showing the standard update dialog in addition
    ///     to Forced mode behavior.
    /// </summary>
    [XmlEnum("2")] ForcedDownload
}

/// <summary>
///     Main class that lets you auto-update applications by setting some static fields and executing its Start method.
/// </summary>
public static class AutoUpdater
{
    /// <summary>
    ///     A delegate type to handle how to exit the application after an update is downloaded.
    /// </summary>
    public delegate void ApplicationExitEventHandler();

    /// <summary>
    ///     A delegate type for hooking up update notifications.
    /// </summary>
    /// <param name="args">
    ///     An object containing all the parameters received from AppCast XML file. If there is an error
    ///     while looking for the XML file, then this object will be null.
    /// </param>
    public delegate void CheckForUpdateEventHandler(UpdateInfoEventArgs args);

    /// <summary>
    ///     A delegate type for hooking up parsing logic.
    /// </summary>
    /// <param name="args">An object containing the AppCast file received from the server.</param>
    public delegate void ParseUpdateInfoHandler(ParseUpdateInfoEventArgs args);

    private static bool _isWinFormsApplication;

    // The "remind later" timer checks again with the assembly the app gave to Start.
    private static Assembly _mainAssembly;

    private static IWin32Window _owner;

    private static Timer _remindLaterTimer;

    internal static Uri BaseUri;

    internal static bool Running;

    /// <summary>
    ///     URL of the XML file that contains information about the latest version of the application.
    /// </summary>
    public static string AppCastURL;

    /// <summary>
    ///     Set the Application Title shown in the Update dialog. Although AutoUpdater.NET will get it automatically, you can
    ///     set this property if you like to give a custom Title.
    /// </summary>
    public static string AppTitle;

    /// <summary>
    ///     Set Basic Authentication credentials to navigate to the change log URL.
    /// </summary>
    public static IAuthentication BasicAuthChangeLog;

    /// <summary>
    ///     Set Basic Authentication credentials required to download the file.
    /// </summary>
    public static IAuthentication BasicAuthDownload;

    /// <summary>
    ///     Set Basic Authentication credentials required to download the XML file.
    /// </summary>
    public static IAuthentication BasicAuthXML;

    /// <summary>
    ///     Set this to true if you want to clear the application directory before extracting the update.
    /// </summary>
    public static bool ClearAppDirectory = false;

    /// <summary>
    ///     Set it to a folder path where you want to download the update file. If not provided, then it defaults to the Temp
    ///     folder. Don't use a folder other users can write to, like one under C:\ProgramData, as the installer or
    ///     ZipExtractor runs from it as administrator.
    /// </summary>
    public static string DownloadPath;

    /// <summary>
    ///     If you are using a zip file as an update file, then you can set this value to a new executable path relative to the
    ///     installation directory. Absolute paths and paths outside the installation directory are not launched.
    /// </summary>
    public static string ExecutablePath;

    /// <summary>
    ///     Login/password/domain for FTP-request
    /// </summary>
    public static NetworkCredential FtpCredentials;

    /// <summary>
    ///     Set the User-Agent string to be used for HTTP web requests.
    /// </summary>
    public static string HttpUserAgent;

    /// <summary>
    ///     Set this to change the icon shown on the updater dialog.
    /// </summary>
    public static Bitmap Icon;

    /// <summary>
    ///     If you are using a zip file as an update file, then you can set this value to a path where your app is installed.
    ///     This is only necessary when your installation directory differs from your executable path.
    /// </summary>
    public static string InstallationPath;

    /// <summary>
    ///     You can set this field to your current version if you don't want to determine the version from the assembly.
    /// </summary>
    public static Version InstalledVersion;

    /// <summary>
    ///     If this is true users see dialog where they can set remind later value; otherwise it will take the interval from
    ///     RemindLaterAt and RemindLaterTimeSpan fields.
    /// </summary>
    public static bool LetUserSelectRemindLater = true;

    /// <summary>
    ///     Set this to true if you want to ignore previously assigned Remind Later and Skip settings. It will also hide Remind
    ///     Later and Skip buttons.
    /// </summary>
    public static bool Mandatory;

    /// <summary>
    ///     Opens the download URL in the default browser if true. Very useful if you have a portable application.
    /// </summary>
    public static bool OpenDownloadPage;

    /// <summary>
    ///     Set this to an instance implementing the IPersistenceProvider interface for using a data storage method different
    ///     from the default Windows registry-based one.
    /// </summary>
    public static IPersistenceProvider PersistenceProvider;

    /// <summary>
    ///     Set Proxy server to use for all the HTTP and HTTPS requests in AutoUpdater.NET. FTP connects directly.
    /// </summary>
    public static IWebProxy Proxy;

    /// <summary>
    ///     Set this to the public key created by AppCastSigner to accept only AppCast files signed with its private key.
    ///     Signed AppCast files must also include a checksum of the update file, which should use SHA256 or stronger.
    /// </summary>
    public static string PublicKey;

    /// <summary>
    ///     Remind Later interval after the user should be reminded of the update.
    /// </summary>
    public static int RemindLaterAt = 2;

    /// <summary>
    ///     Set if RemindLaterAt interval should be in Minutes, Hours, or Days.
    /// </summary>
    public static RemindLaterFormat RemindLaterTimeSpan = RemindLaterFormat.Days;

    /// <summary>
    ///     AutoUpdater.NET will report errors if this is true.
    /// </summary>
    public static bool ReportErrors = false;

    /// <summary>
    ///     Set this to false if your application doesn't need administrator privileges to replace the old version, such as a
    ///     per-user install under %LocalAppData%, where elevating would let other programs redirect the elevated writes.
    /// </summary>
    public static bool RunUpdateAsAdmin = true;

    /// <summary>
    ///     Decides whether to trust an HTTPS or FTPS certificate, such as a self-signed one. Return true to accept it.
    ///     The callback runs on a background thread, and HTTPS reads it only once, so set it before calling Start.
    /// </summary>
    public static Func<Uri, X509Certificate2, X509Chain, SslPolicyErrors, bool> ServerCertificateValidationCallback;

    /// <summary>
    ///     If this is true, users can see the Remind Later button.
    /// </summary>
    public static bool ShowRemindLaterButton = true;

    /// <summary>
    ///     If this is true, users can see the skip button.
    /// </summary>
    public static bool ShowSkipButton = true;

    /// <summary>
    ///     Set this to true if you want to run the update check synchronously.
    /// </summary>
    public static bool Synchronous = false;

    /// <summary>
    ///     Modify TopMost property of all dialogs.
    /// </summary>
    public static bool TopMost = false;

    /// <summary>
    ///     Set this if you want the default update form to have a different size.
    /// </summary>
    public static Size? UpdateFormSize = null;

    /// <summary>
    ///     Set this to any of the available modes to change the behavior of the Mandatory flag.
    /// </summary>
    public static Mode UpdateMode;

    /// <summary>
    ///     An event that developers can use to exit the application gracefully.
    /// </summary>
    public static event ApplicationExitEventHandler ApplicationExitEvent;

    /// <summary>
    ///     An event that clients can use to be notified whenever the update is checked.
    /// </summary>
    public static event CheckForUpdateEventHandler CheckForUpdateEvent;

    /// <summary>
    ///     An event that clients can use to be notified whenever the AppCast file needs parsing.
    /// </summary>
    public static event ParseUpdateInfoHandler ParseUpdateInfoEvent;

    /// <summary>
    ///     Set the owner for all dialogs.
    /// </summary>
    /// <param name="obj">WPF Window or Windows Form object to be used as the owner for all dialogs.</param>
    public static void SetOwner(object obj)
    {
        _owner = obj switch
        {
            Form form => form,
            Window window => new Wpf32Window(window),
            _ => _owner
        };
    }

    /// <summary>
    ///     Start checking for a new version of the application and display a dialog to the user if an update is available.
    /// </summary>
    /// <param name="myAssembly">Assembly to use for version checking.</param>
    public static void Start(Assembly myAssembly = null)
    {
        Start(AppCastURL, myAssembly);
    }

    /// <summary>
    ///     Start checking for a new version of the application via FTP and display a dialog to the user if an update is
    ///     available.
    /// </summary>
    /// <param name="appCast">FTP URL of the XML file that contains information about the latest version of the application.</param>
    /// <param name="ftpCredentials">Credentials required to connect to FTP server.</param>
    /// <param name="myAssembly">Assembly to use for version checking.</param>
    public static void Start(string appCast, NetworkCredential ftpCredentials, Assembly myAssembly = null)
    {
        FtpCredentials = ftpCredentials;
        Start(appCast, myAssembly);
    }

    /// <summary>
    ///     Start checking for a new version of the application and display a dialog to the user if an update is available.
    /// </summary>
    /// <param name="appCast">URL of the XML file that contains information about the latest version of the application.</param>
    /// <param name="myAssembly">Assembly to use for version checking.</param>
    public static void Start(string appCast, Assembly myAssembly = null)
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

        if (Mandatory && _remindLaterTimer != null)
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

        AppCastURL = appCast;

        _isWinFormsApplication = Application.MessageLoop;

        if (!_isWinFormsApplication)
        {
            Application.EnableVisualStyles();
        }

        _mainAssembly = myAssembly ?? Assembly.GetEntryAssembly();

        if (Synchronous)
        {
            try
            {
                object result = CheckUpdate(_mainAssembly);

                if (StartUpdate(result))
                {
                    return;
                }

                Running = false;
            }
            catch (Exception exception)
            {
                ShowError(exception);
            }
        }
        else
        {
            using var backgroundWorker = new BackgroundWorker();

            backgroundWorker.DoWork += (_, args) =>
            {
                var mainAssembly = args.Argument as Assembly;

                args.Result = CheckUpdate(mainAssembly);
            };

            backgroundWorker.RunWorkerCompleted += (_, args) =>
            {
                if (args.Error != null)
                {
                    ShowError(args.Error);
                }
                else
                {
                    if (!args.Cancelled && StartUpdate(args.Result))
                    {
                        return;
                    }

                    Running = false;
                }
            };

            backgroundWorker.RunWorkerAsync(_mainAssembly);
        }
    }

    private static object CheckUpdate(Assembly mainAssembly)
    {
        var companyAttribute =
            (AssemblyCompanyAttribute) GetAttribute(mainAssembly, typeof(AssemblyCompanyAttribute));
        string appCompany = companyAttribute != null ? companyAttribute.Company : "";

        if (string.IsNullOrEmpty(AppTitle))
        {
            var titleAttribute =
                (AssemblyTitleAttribute) GetAttribute(mainAssembly, typeof(AssemblyTitleAttribute));
            AppTitle = titleAttribute != null ? titleAttribute.Title : mainAssembly.GetName().Name;
        }

        string registryLocation = !string.IsNullOrEmpty(appCompany)
            ? $@"Software\{appCompany}\{AppTitle}\AutoUpdater"
            : $@"Software\{AppTitle}\AutoUpdater";

        PersistenceProvider ??= new RegistryPersistenceProvider(registryLocation);

        UpdateInfoEventArgs args;
        string xml = null;

        if (AppCastURL != null)
        {
            BaseUri = new Uri(AppCastURL);
            xml = ReadAppCast(BaseUri);
        }
        else if (!string.IsNullOrEmpty(PublicKey))
        {
            // The signature can only be checked on a file downloaded from AppCastURL.
            throw new InvalidOperationException("AppCastURL is required when PublicKey is set.");
        }

        if (ParseUpdateInfoEvent == null)
        {
            if (string.IsNullOrEmpty(xml))
            {
                throw new Exception("It is required to handle ParseUpdateInfoEvent when XML url is not specified.");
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

        if (string.IsNullOrEmpty(args?.CurrentVersion) || string.IsNullOrEmpty(args.DownloadURL))
        {
            throw new MissingFieldException();
        }

        args.InstalledVersion = InstalledVersion ?? mainAssembly.GetName().Version;
        args.IsUpdateAvailable = new Version(args.CurrentVersion) > args.InstalledVersion;

        if (!Mandatory)
        {
            if (string.IsNullOrEmpty(args.Mandatory.MinimumVersion) ||
                args.InstalledVersion < new Version(args.Mandatory.MinimumVersion))
            {
                Mandatory = args.Mandatory.Value;
                UpdateMode = args.Mandatory.UpdateMode;
            }
        }

        // The signature covers the update file only through its checksum, so the checksum may only be missing when the
        // download page opens instead. Mode.ForcedDownload ignores OpenDownloadPage and downloads the update anyway.
        bool downloadsUpdate = !OpenDownloadPage || (Mandatory && UpdateMode == Mode.ForcedDownload);
        if (!string.IsNullOrEmpty(PublicKey) && downloadsUpdate && string.IsNullOrWhiteSpace(args.CheckSum?.Value))
        {
            throw new CryptographicException(Resources.ChecksumRequiredMessage);
        }

        if (Mandatory)
        {
            ShowRemindLaterButton = false;
            ShowSkipButton = false;
        }
        else
        {
            // Read the persisted state from the persistence provider.
            // This method makes the persistence handling independent of the storage method.
            Version skippedVersion = PersistenceProvider.GetSkippedVersion();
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
                    PersistenceProvider.SetSkippedVersion(null);
                }
            }

            DateTime? remindLaterAt = PersistenceProvider.GetRemindLater();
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

    private static string ReadAppCast(Uri uri)
    {
        var downloader = new Downloader(BasicAuthXML);
        byte[] data = downloader.DownloadData(uri);

        Encoding encoding;

        if (string.IsNullOrEmpty(PublicKey))
        {
            // Without a charset or byte order mark, WebClient fell back to Encoding.Default.
            // That is the ANSI code page on .NET Framework and UTF-8 on .NET Core.
            encoding = downloader.Encoding ?? Encoding.Default;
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

    private static bool StartUpdate(object result)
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
                    if (Mandatory && UpdateMode == Mode.ForcedDownload)
                    {
                        DownloadUpdate(args);
                        Exit();
                    }
                    else
                    {
                        if (Thread.CurrentThread.GetApartmentState().Equals(ApartmentState.STA))
                        {
                            ShowUpdateForm(args);
                        }
                        else
                        {
                            var thread = new Thread(new ThreadStart(delegate { ShowUpdateForm(args); }));
                            thread.CurrentCulture =
                                thread.CurrentUICulture = CultureInfo.CurrentCulture;
                            thread.SetApartmentState(ApartmentState.STA);
                            thread.Start();
                            thread.Join();
                        }
                    }

                    return true;
                }

                if (ReportErrors)
                {
                    MessageBox.Show(_owner,
                        Resources.UpdateUnavailableMessage,
                        Resources.UpdateUnavailableCaption,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        return false;
    }

    private static void ShowError(Exception exception)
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
                    MessageBox.Show(_owner,
                        Resources.UpdateCheckFailedMessage,
                        Resources.UpdateCheckFailedCaption,
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                else
                {
                    MessageBox.Show(_owner,
                        exception.Message,
                        exception.GetType().ToString(),
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        Running = false;
    }

    /// <summary>
    ///     Detects and exits all instances of a running assembly, including current.
    /// </summary>
    internal static void Exit()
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

    private static Attribute GetAttribute(Assembly assembly, Type attributeType)
    {
        object[] attributes = assembly.GetCustomAttributes(attributeType, false);
        if (attributes.Length == 0)
        {
            return null;
        }

        return (Attribute) attributes[0];
    }

    internal static string GetUserAgent()
    {
        return string.IsNullOrEmpty(HttpUserAgent) ? "AutoUpdater.NET" : HttpUserAgent;
    }

    internal static void SetTimer(DateTime remindLater)
    {
        TimeSpan timeSpan = remindLater - DateTime.Now;

        SynchronizationContext context = SynchronizationContext.Current;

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
                Start(_mainAssembly);
            }
        }
    }

    /// <summary>
    ///     Opens the Download window that downloads the update and execute the installer when download completes.
    /// </summary>
    public static bool DownloadUpdate(UpdateInfoEventArgs args)
    {
        using var downloadDialog = new DownloadUpdateDialog(args);

        try
        {
            return downloadDialog.ShowDialog(_owner).Equals(DialogResult.OK);
        }
        catch (TargetInvocationException)
        {
            // ignored
        }

        return false;
    }

    /// <summary>
    ///     Shows a standard update dialog.
    /// </summary>
    public static void ShowUpdateForm(UpdateInfoEventArgs args)
    {
        using var updateForm = new UpdateForm(args);

        if (UpdateFormSize.HasValue)
        {
            updateForm.Size = UpdateFormSize.Value;
        }

        DialogResult result = updateForm.ShowDialog(_owner);

        // A forced update exits when the user closes the form, but not when the download page failed to open.
        if (result == DialogResult.OK || (Mandatory && UpdateMode == Mode.Forced && result == DialogResult.Cancel))
        {
            Exit();
        }
    }
}