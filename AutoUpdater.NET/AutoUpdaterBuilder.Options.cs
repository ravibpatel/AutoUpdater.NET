#nullable enable annotations

using System;
using System.Drawing;
using System.Net;
using System.Net.Security;
using System.Reflection;
using System.Security.Cryptography.X509Certificates;
using System.Windows;
using System.Windows.Forms;
using AutoUpdaterDotNET.Properties;
using Size = System.Drawing.Size;

namespace AutoUpdaterDotNET;

public sealed partial class AutoUpdaterBuilder
{
    internal IAuthentication? AppCastAuthentication { get; set; }
    internal string? AppCastUrl { get; set; }

    // The default comes from MainAssembly, which Start sets, so it's filled in when first read.
    // An unmanaged host, such as an Office add-in, has no entry assembly, so the title stays empty there.
    internal string? AppTitle
    {
        get
        {
            if (string.IsNullOrEmpty(field) && MainAssembly != null)
            {
                field = MainAssembly.GetCustomAttribute<AssemblyTitleAttribute>()?.Title ??
                        MainAssembly.GetName().Name;
            }

            return field;
        }
        set;
    }

    internal Func<Uri, X509Certificate2?, X509Chain?, SslPolicyErrors, bool>? CertificateValidationCallback
    {
        get;
        set;
    }

    internal IAuthentication? ChangelogAuthentication { get; set; }
    internal bool ClearAppDirectory { get; set; }
    internal IAuthentication? DownloadAuthentication { get; set; }
    internal string? DownloadPath { get; set; }
    internal string? ExecutablePath { get; set; }
    internal NetworkCredential? FtpCredentials { get; set; }
    internal Bitmap? Icon { get; set; }
    internal string? InstallationPath { get; set; }

    internal Version? InstalledVersion { get; set; }

    // The mode of a mandatory update, or null when the update is optional.
    internal Mode? Mandatory { get; set; }
    internal bool OpenDownloadPage { get; set; }
    internal IWin32Window? Owner { get; set; }
    internal IWebProxy? Proxy { get; set; }

    internal string? PublicKey { get; set; }

    // Null lets the user choose the interval when they press Remind Later.
    internal TimeSpan? ReminderAfter { get; set; }
    internal bool ReportErrors { get; set; }
    internal bool RunUpdateAsAdmin { get; set; } = true;
    internal bool ShowRemindLaterButton { get; set; } = true;
    internal bool ShowSkipButton { get; set; } = true;

    // The default registry key includes the title, so it's also filled in when first read.
    internal IUpdaterStorage Storage
    {
        get
        {
            if (field == null)
            {
                string appCompany = MainAssembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company;
                string registryLocation = !string.IsNullOrEmpty(appCompany)
                    ? $@"Software\{appCompany}\{AppTitle}\AutoUpdater"
                    : $@"Software\{AppTitle}\AutoUpdater";
                field = new RegistryStorage(registryLocation);
            }

            return field;
        }
        set;
    }

    internal bool TopMost { get; set; }
    internal Size? UpdateDialogSize { get; set; }
    internal string? UserAgent { get; set; }

    internal AutoUpdater.ApplicationExitEventHandler? ApplicationExitEvent { get; set; }
    internal AutoUpdater.CheckForUpdateEventHandler? CheckForUpdateEvent { get; set; }
    internal AutoUpdater.ParseUpdateInfoHandler? ParseUpdateInfoEvent { get; set; }

    /// <summary>
    ///     Sets the authentication needed to download the AppCast file.
    /// </summary>
    public AutoUpdaterBuilder WithAppCastAuthentication(IAuthentication authentication)
    {
        AppCastAuthentication = authentication;
        return this;
    }

    /// <summary>
    ///     Sets the application title shown in the update dialog, instead of the title of the assembly.
    /// </summary>
    public AutoUpdaterBuilder WithAppTitle(string appTitle)
    {
        AppTitle = appTitle;
        return this;
    }

    /// <summary>
    ///     Sets the authentication needed to show the changelog.
    /// </summary>
    public AutoUpdaterBuilder WithChangelogAuthentication(IAuthentication authentication)
    {
        ChangelogAuthentication = authentication;
        return this;
    }

    /// <summary>
    ///     Sets the authentication needed to download the update file.
    /// </summary>
    public AutoUpdaterBuilder WithDownloadAuthentication(IAuthentication authentication)
    {
        DownloadAuthentication = authentication;
        return this;
    }

    /// <summary>
    ///     Sets the folder to download the update file to, instead of the Temp folder. Don't use a folder other users
    ///     can write to, like one under C:\ProgramData, as the installer or ZipExtractor runs from it as administrator.
    /// </summary>
    public AutoUpdaterBuilder WithDownloadPath(string downloadPath)
    {
        DownloadPath = downloadPath;
        return this;
    }

    /// <summary>
    ///     Shows a message when the check fails or finds no update.
    /// </summary>
    public AutoUpdaterBuilder WithErrorReporting(bool reportErrors = true)
    {
        ReportErrors = reportErrors;
        return this;
    }

    /// <summary>
    ///     Sets the executable to start after a zip update, relative to the installation directory. Absolute paths and
    ///     paths outside the installation directory are not launched.
    /// </summary>
    public AutoUpdaterBuilder WithExecutablePath(string executablePath)
    {
        ExecutablePath = executablePath;
        return this;
    }

    /// <summary>
    ///     Sets the username, password and domain for FTP URLs.
    /// </summary>
    public AutoUpdaterBuilder WithFtpCredentials(NetworkCredential credentials)
    {
        FtpCredentials = credentials;
        return this;
    }

    /// <summary>
    ///     Sets the icon shown on the updater dialogs.
    /// </summary>
    public AutoUpdaterBuilder WithIcon(Bitmap icon)
    {
        Icon = icon;
        return this;
    }

    /// <summary>
    ///     Sets the folder to extract a zip update file to. This is only needed when the application is installed in a
    ///     different folder than its executable.
    /// </summary>
    public AutoUpdaterBuilder WithInstallationPath(string installationPath)
    {
        InstallationPath = installationPath;
        return this;
    }

    /// <summary>
    ///     Sets the installed version, instead of the version of the assembly.
    /// </summary>
    public AutoUpdaterBuilder WithInstalledVersion(Version installedVersion)
    {
        InstalledVersion = installedVersion;
        return this;
    }

    /// <summary>
    ///     Opens the download URL in the default browser instead of downloading the update. Very useful if you have a
    ///     portable application.
    /// </summary>
    public AutoUpdaterBuilder WithManualDownload(bool openDownloadPage = true)
    {
        OpenDownloadPage = openDownloadPage;
        return this;
    }

    /// <summary>
    ///     Sets the owner of all dialogs.
    /// </summary>
    /// <param name="owner">WPF Window or Windows Form object to own all dialogs, or null for none.</param>
    /// <exception cref="ArgumentException">The owner is neither a Windows Form nor a WPF Window.</exception>
    public AutoUpdaterBuilder WithOwner(object? owner)
    {
        Owner = owner switch
        {
            null => null,
            Window window => new WpfWin32Window(window),
            IWin32Window win32Window => win32Window,
            _ => throw new ArgumentException(Resources.OwnerTypeInvalidMessage, nameof(owner))
        };
        return this;
    }

    /// <summary>
    ///     Sets the proxy server for HTTP and HTTPS requests. FTP connects directly.
    /// </summary>
    public AutoUpdaterBuilder WithProxy(IWebProxy proxy)
    {
        Proxy = proxy;
        return this;
    }

    /// <summary>
    ///     Accepts only AppCast files signed with the private key of this public key, created by AppCastSigner. Signed
    ///     AppCast files must also include a checksum of the update file, which should use SHA256 or stronger.
    /// </summary>
    public AutoUpdaterBuilder WithPublicKey(string publicKey)
    {
        PublicKey = publicKey;
        return this;
    }

    /// <summary>
    ///     Reminds the user after this interval when they press Remind Later, instead of letting them choose it.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     The interval isn't positive, or reaches past DateTime.MaxValue.
    /// </exception>
    public AutoUpdaterBuilder WithRemindLater(TimeSpan interval)
    {
        // Remind Later adds the interval to the current time, which can't go past DateTime.MaxValue.
        if (interval <= TimeSpan.Zero || interval > DateTime.MaxValue - DateTime.Now)
        {
            throw new ArgumentOutOfRangeException(nameof(interval), Resources.RemindLaterIntervalInvalidMessage);
        }

        ReminderAfter = interval;
        return this;
    }

    /// <summary>
    ///     Sets where Remind Later and Skip are saved, instead of the Windows registry.
    /// </summary>
    /// <param name="storage">Storage for the Remind Later and Skip choices, or null for the Windows registry.</param>
    public AutoUpdaterBuilder WithStorage(IUpdaterStorage? storage)
    {
        // The Storage getter falls back to the registry when this is null.
        Storage = storage!;
        return this;
    }

    /// <summary>
    ///     Shows all dialogs on top of other windows.
    /// </summary>
    public AutoUpdaterBuilder WithTopMostDialogs(bool topMost = true)
    {
        TopMost = topMost;
        return this;
    }

    /// <summary>
    ///     Sets the size of the update dialog.
    /// </summary>
    public AutoUpdaterBuilder WithUpdateDialogSize(Size updateDialogSize)
    {
        UpdateDialogSize = updateDialogSize;
        return this;
    }

    /// <summary>
    ///     Sets the User-Agent string for HTTP requests.
    /// </summary>
    public AutoUpdaterBuilder WithUserAgent(string userAgent)
    {
        UserAgent = userAgent;
        return this;
    }

    /// <summary>
    ///     Runs the update without administrator privileges. Use it for a per-user install under %LocalAppData%,
    ///     where elevating would let other programs redirect the elevated writes.
    /// </summary>
    public AutoUpdaterBuilder WithoutAdminRights(bool withoutAdminRights = true)
    {
        RunUpdateAsAdmin = !withoutAdminRights;
        return this;
    }

    /// <summary>
    ///     Deletes the files of the old version before extracting a zip update file, so files the new version no longer
    ///     has don't stay behind. This empties the whole application folder, including files your app keeps there.
    /// </summary>
    public AutoUpdaterBuilder WithoutOldFiles(bool withoutOldFiles = true)
    {
        ClearAppDirectory = withoutOldFiles;
        return this;
    }

    /// <summary>
    ///     Hides the Remind Later button.
    /// </summary>
    public AutoUpdaterBuilder WithoutRemindLaterButton(bool hideRemindLaterButton = true)
    {
        ShowRemindLaterButton = !hideRemindLaterButton;
        return this;
    }

    /// <summary>
    ///     Hides the Skip button.
    /// </summary>
    public AutoUpdaterBuilder WithoutSkipButton(bool hideSkipButton = true)
    {
        ShowSkipButton = !hideSkipButton;
        return this;
    }

    /// <summary>
    ///     Makes the update mandatory, whatever the AppCast file says. This ignores the Remind Later and Skip choices
    ///     the user made before, and hides both buttons.
    /// </summary>
    /// <param name="updateMode">What else changes for the mandatory update.</param>
    public AutoUpdaterBuilder AsMandatory(Mode updateMode = Mode.Normal)
    {
        Mandatory = updateMode;
        return this;
    }

    /// <summary>
    ///     Exits the application with this handler after an update is downloaded, instead of closing it.
    /// </summary>
    public AutoUpdaterBuilder OnApplicationExit(AutoUpdater.ApplicationExitEventHandler handler)
    {
        ApplicationExitEvent = handler;
        return this;
    }

    /// <summary>
    ///     Decides whether to trust an HTTPS or FTPS certificate, such as a self-signed one. Return true to accept it.
    ///     The callback runs on a background thread.
    /// </summary>
    public AutoUpdaterBuilder OnCertificateValidation(
        Func<Uri, X509Certificate2?, X509Chain?, SslPolicyErrors, bool> callback
    )
    {
        CertificateValidationCallback = callback;
        return this;
    }

    /// <summary>
    ///     Gives the result of the check to this handler, instead of showing the update dialog. The handler isn't
    ///     called for a version the user skipped, and while a Remind Later is pending it's called when the reminder
    ///     is due.
    /// </summary>
    public AutoUpdaterBuilder OnCheckForUpdate(AutoUpdater.CheckForUpdateEventHandler handler)
    {
        CheckForUpdateEvent = handler;
        return this;
    }

    /// <summary>
    ///     Parses the AppCast file with this handler, for example to read JSON instead of XML.
    /// </summary>
    public AutoUpdaterBuilder OnParseUpdateInfo(AutoUpdater.ParseUpdateInfoHandler handler)
    {
        ParseUpdateInfoEvent = handler;
        return this;
    }

    internal string GetUserAgent()
    {
        return string.IsNullOrEmpty(UserAgent) ? "AutoUpdater.NET" : UserAgent;
    }
}