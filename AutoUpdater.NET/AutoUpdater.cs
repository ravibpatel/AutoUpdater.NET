using System;
using System.Drawing;
using System.Net;
using System.Reflection;
using System.Windows;
using System.Windows.Forms;
using Size = System.Drawing.Size;

namespace AutoUpdaterDotNET;

/// <summary>
///     Main class that lets you auto-update applications. Call Create with the URL of the AppCast file, set options with
///     the fluent methods of the builder it returns, and call Start.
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

    private static IWin32Window _owner;

    /// <summary>
    ///     URL of the XML file that contains information about the latest version of the application.
    /// </summary>
    [Obsolete("Pass the URL to AutoUpdater.Create(appCastUrl) instead.")]
    public static string AppCastURL;

    /// <summary>
    ///     Set the Application Title shown in the Update dialog. Although AutoUpdater.NET will get it automatically, you can
    ///     set this property if you like to give a custom Title.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithAppTitle() instead.")]
    public static string AppTitle;

    /// <summary>
    ///     Set Basic Authentication credentials to navigate to the change log URL.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithChangelogAuthentication() instead.")]
    public static IAuthentication BasicAuthChangeLog;

    /// <summary>
    ///     Set Basic Authentication credentials required to download the file.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithDownloadAuthentication() instead.")]
    public static IAuthentication BasicAuthDownload;

    /// <summary>
    ///     Set Basic Authentication credentials required to download the XML file.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithAppCastAuthentication() instead.")]
    public static IAuthentication BasicAuthXML;

    /// <summary>
    ///     Set this to true if you want to clear the application directory before extracting the update.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithoutOldFiles() instead.")]
    public static bool ClearAppDirectory = false;

    /// <summary>
    ///     Set it to a folder path where you want to download the update file. If not provided, then it defaults to the Temp
    ///     folder. Don't use a folder other users can write to, like one under C:\ProgramData, as the installer or
    ///     ZipExtractor runs from it as administrator.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithDownloadPath() instead.")]
    public static string DownloadPath;

    /// <summary>
    ///     If you are using a zip file as an update file, then you can set this value to a new executable path relative to the
    ///     installation directory. Absolute paths and paths outside the installation directory are not launched.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithExecutablePath() instead.")]
    public static string ExecutablePath;

    /// <summary>
    ///     Login/password/domain for FTP-request
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithFtpCredentials() instead.")]
    public static NetworkCredential FtpCredentials;

    /// <summary>
    ///     Set the User-Agent string to be used for HTTP web requests.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithUserAgent() instead.")]
    public static string HttpUserAgent;

    /// <summary>
    ///     Set this to change the icon shown on the updater dialog.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithIcon() instead.")]
    public static Bitmap Icon;

    /// <summary>
    ///     If you are using a zip file as an update file, then you can set this value to a path where your app is installed.
    ///     This is only necessary when your installation directory differs from your executable path.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithInstallationPath() instead.")]
    public static string InstallationPath;

    /// <summary>
    ///     You can set this field to your current version if you don't want to determine the version from the assembly.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithInstalledVersion() instead.")]
    public static Version InstalledVersion;

    /// <summary>
    ///     If this is true users see dialog where they can set remind later value; otherwise it will take the interval from
    ///     RemindLaterAt and RemindLaterTimeSpan fields.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithRemindLater() instead.")]
    public static bool LetUserSelectRemindLater = true;

    /// <summary>
    ///     Set this to true if you want to ignore previously assigned Remind Later and Skip settings. It will also hide Remind
    ///     Later and Skip buttons.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).AsMandatory() instead.")]
    public static bool Mandatory;

    /// <summary>
    ///     Opens the download URL in the default browser if true. Very useful if you have a portable application.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithManualDownload() instead.")]
    public static bool OpenDownloadPage;

    /// <summary>
    ///     Set this to an instance implementing the IPersistenceProvider interface for using a data storage method different
    ///     from the default Windows registry-based one.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithStorage() instead.")]
    public static IPersistenceProvider PersistenceProvider;

    /// <summary>
    ///     Set Proxy server to use for all the HTTP and HTTPS requests in AutoUpdater.NET. FTP connects directly.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithProxy() instead.")]
    public static IWebProxy Proxy;

    /// <summary>
    ///     Remind Later interval after the user should be reminded of the update.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithRemindLater() instead.")]
    public static int RemindLaterAt = 2;

    /// <summary>
    ///     Set if RemindLaterAt interval should be in Minutes, Hours, or Days.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithRemindLater() instead.")]
    public static RemindLaterFormat RemindLaterTimeSpan = RemindLaterFormat.Days;

    /// <summary>
    ///     AutoUpdater.NET will report errors if this is true.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithErrorReporting() instead.")]
    public static bool ReportErrors = false;

    /// <summary>
    ///     Set this to false if your application doesn't need administrator privileges to replace the old version, such as a
    ///     per-user install under %LocalAppData%, where elevating would let other programs redirect the elevated writes.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithoutAdminRights() instead.")]
    public static bool RunUpdateAsAdmin = true;

    /// <summary>
    ///     If this is true, users can see the Remind Later button.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithoutRemindLaterButton() instead.")]
    public static bool ShowRemindLaterButton = true;

    /// <summary>
    ///     If this is true, users can see the skip button.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithoutSkipButton() instead.")]
    public static bool ShowSkipButton = true;

    /// <summary>
    ///     Set this to true if you want to run the update check synchronously.
    /// </summary>
    [Obsolete("Use await AutoUpdater.Create(appCastUrl).StartAsync() instead.")]
    public static bool Synchronous = false;

    /// <summary>
    ///     Modify TopMost property of all dialogs.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithTopMostDialogs() instead.")]
    public static bool TopMost = false;

    /// <summary>
    ///     Set this if you want the default update form to have a different size.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithUpdateDialogSize() instead.")]
    public static Size? UpdateFormSize = null;

    /// <summary>
    ///     Set this to any of the available modes to change the behavior of the Mandatory flag.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).AsMandatory(updateMode) instead.")]
    public static Mode UpdateMode;

    /// <summary>
    ///     An event that developers can use to exit the application gracefully.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).OnApplicationExit() instead.")]
    public static event ApplicationExitEventHandler ApplicationExitEvent;

    /// <summary>
    ///     An event that clients can use to be notified whenever the update is checked.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).OnCheckForUpdate() instead.")]
    public static event CheckForUpdateEventHandler CheckForUpdateEvent;

    /// <summary>
    ///     An event that clients can use to be notified whenever the AppCast file needs parsing.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).OnParseUpdateInfo() instead.")]
    public static event ParseUpdateInfoHandler ParseUpdateInfoEvent;

    /// <summary>
    ///     Returns a builder that checks the AppCast file at this URL. Set its options with its fluent methods, then
    ///     call its Start method.
    /// </summary>
    /// <param name="appCastUrl">
    ///     URL of the XML file that contains information about the latest version of the application. It can be null when
    ///     an OnParseUpdateInfo handler gives the update information.
    /// </param>
    public static AutoUpdaterBuilder Create(string appCastUrl)
    {
        return new AutoUpdaterBuilder { AppCastUrl = appCastUrl };
    }

    /// <summary>
    ///     Set the owner for all dialogs.
    /// </summary>
    /// <param name="obj">WPF Window or Windows Form object to be used as the owner for all dialogs.</param>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithOwner() instead.")]
    public static void SetOwner(object obj)
    {
        _owner = obj switch
        {
            Form form => form,
            Window window => new WpfWin32Window(window),
            _ => _owner
        };
    }

    /// <summary>
    ///     Start checking for a new version of the application and display a dialog to the user if an update is available.
    /// </summary>
    /// <param name="myAssembly">Assembly to use for version checking.</param>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).Start() instead.")]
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
    [Obsolete("Use AutoUpdater.Create(appCastUrl).WithFtpCredentials().Start() instead.")]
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
    [Obsolete("Use AutoUpdater.Create(appCastUrl).Start() instead.")]
    public static void Start(string appCast, Assembly myAssembly = null)
    {
        AppCastURL = appCast;
        // The check and its dialogs use the static fields as they are now, so changing one later has no effect.
        AutoUpdaterBuilder updater = LegacyBuilder();
        if (Synchronous)
        {
            // A synchronous check never pauses, so waiting can't block, and the caller's try/catch sees its exceptions.
            updater.StartAsync(myAssembly).GetAwaiter().GetResult();
        }
        else
        {
            updater.Start(myAssembly);
        }
    }

    // The obsolete Start checks with these settings, and so does update information that an app made without a check.
#pragma warning disable CS0618
    private static AutoUpdaterBuilder LegacyBuilder()
    {
        return new AutoUpdaterBuilder
        {
            AppCastUrl = AppCastURL,
            AppTitle = AppTitle,
            ChangelogAuthentication = BasicAuthChangeLog,
            DownloadAuthentication = BasicAuthDownload,
            AppCastAuthentication = BasicAuthXML,
            ClearAppDirectory = ClearAppDirectory,
            DownloadPath = DownloadPath,
            ExecutablePath = ExecutablePath,
            FtpCredentials = FtpCredentials,
            UserAgent = HttpUserAgent,
            Icon = Icon,
            InstallationPath = InstallationPath,
            InstalledVersion = InstalledVersion,
            Mandatory = Mandatory ? UpdateMode : null,
            OpenDownloadPage = OpenDownloadPage,
            Owner = _owner,
            Storage = PersistenceProvider,
            Proxy = Proxy,
            ReminderAfter = LetUserSelectRemindLater
                ? null
                : RemindLaterTimeSpan switch
                {
                    RemindLaterFormat.Days => TimeSpan.FromDays(RemindLaterAt),
                    RemindLaterFormat.Hours => TimeSpan.FromHours(RemindLaterAt),
                    RemindLaterFormat.Minutes => TimeSpan.FromMinutes(RemindLaterAt),
                    _ => TimeSpan.Zero
                },
            ReportErrors = ReportErrors,
            RunUpdateAsAdmin = RunUpdateAsAdmin,
            ShowRemindLaterButton = ShowRemindLaterButton,
            ShowSkipButton = ShowSkipButton,
            Synchronous = Synchronous,
            TopMost = TopMost,
            UpdateDialogSize = UpdateFormSize,
            ApplicationExitEvent = ApplicationExitEvent,
            CheckForUpdateEvent = CheckForUpdateEvent,
            ParseUpdateInfoEvent = ParseUpdateInfoEvent
        };
    }
#pragma warning restore CS0618

    /// <summary>
    ///     Opens the Download window that downloads the update and execute the installer when download completes.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).DownloadUpdate(args) instead.")]
    public static bool DownloadUpdate(UpdateInfoEventArgs args)
    {
        args.Settings ??= LegacyBuilder();
        return args.Settings.DownloadUpdate(args);
    }

    /// <summary>
    ///     Shows a standard update dialog.
    /// </summary>
    [Obsolete("Use AutoUpdater.Create(appCastUrl).ShowUpdateDialog(args) instead.")]
    public static void ShowUpdateForm(UpdateInfoEventArgs args)
    {
        args.Settings ??= LegacyBuilder();
        args.Settings.ShowUpdateDialog(args);
    }
}
