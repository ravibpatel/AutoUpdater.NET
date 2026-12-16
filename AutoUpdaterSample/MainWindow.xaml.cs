using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Security;
using System.Reflection;
using System.Security.Cryptography.X509Certificates;
using System.Security.Principal;
using System.Windows;
using AutoUpdaterDotNET;

namespace AutoUpdaterSample;

/// <summary>
///     Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow
{
    public MainWindow()
    {
        InitializeComponent();
        var assembly = Assembly.GetEntryAssembly();
        LabelVersion.Content = $"Current Version: {assembly?.GetName().Version}";

        using WindowsIdentity identity = WindowsIdentity.GetCurrent();
        bool isElevated = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        LabelRunningAs.Content = $"Running: {(isElevated ? "Elevated" : "Unelevated")}";

        // Uncomment the following lines to change the current language by changing the current thread culture as shown below.
        // Thread.CurrentThread.CurrentCulture =
        //     Thread.CurrentThread.CurrentUICulture = CultureInfo.CreateSpecificCulture("en");

        MessageBox.Show(string.Join(Environment.NewLine, Environment.GetCommandLineArgs()));
    }

    private void ButtonCheckForUpdate_Click(object sender, RoutedEventArgs e)
    {
        AutoUpdaterBuilder updater = AutoUpdater.Create("https://rbsoft.org/updates/AutoUpdaterTest.xml");

        // Uncomment the following lines if your XML file can only be accessed through FTP.
        // updater = AutoUpdater.Create("ftp://rbsoft.org/updates/AutoUpdaterTest.xml")
        //     .WithFtpCredentials(new NetworkCredential("FtpUserName", "FtpPassword"));

        // Uncomment the following lines to handle parsing logic of a custom JSON file.
        // updater = AutoUpdater.Create("https://rbsoft.org/updates/AutoUpdaterTest.json");
        // updater.OnParseUpdateInfo(args =>
        // {
        //     dynamic? json = JsonConvert.DeserializeObject(args.RemoteData);
        //     if (json != null)
        //     {
        //         args.UpdateInfo = new UpdateInfoEventArgs
        //         {
        //             CurrentVersion = json.version,
        //             ChangelogURL = json.changelog,
        //             DownloadURL = json.url,
        //             Mandatory = new Mandatory
        //             {
        //                 Value = json.mandatory.value,
        //                 UpdateMode = json.mandatory.mode,
        //                 MinimumVersion = json.mandatory.minVersion
        //             },
        //             CheckSum = new CheckSum
        //             {
        //                 Value = json.checksum.value,
        //                 HashingAlgorithm = json.checksum.hashingAlgorithm
        //             }
        //         };
        //     }
        // });

        // Change false to true to run the update process without admin privileges.
        updater.WithoutAdminRights(false);

        // Uncomment the following line if you want to open the download page instead of downloading the update file when the user clicks on the download button.
        // updater.WithManualDownload();

        // Uncomment the following line if you don't want the user to select remind later time in the AutoUpdater notification window.
        // updater.WithRemindLater(TimeSpan.FromDays(2));

        // Uncomment the following line if you don't want to show the Skip button.
        // updater.WithoutSkipButton();

        // Uncomment the following line if you don't want to show the Remind Later button.
        // updater.WithoutRemindLaterButton();

        // Uncomment the following line to show the custom application title in the AutoUpdater notification window.
        // updater.WithAppTitle("My Custom Application Title");

        // Uncomment the following line if you want to show errors.
        updater.WithErrorReporting();

        // Uncomment the following lines if you want to handle how your application will exit when the application finishes downloading the update.
        // updater.OnApplicationExit(() =>
        // {
        //     Title = @"Closing application...";
        //     Thread.Sleep(5000);
        //     Application.Current.Shutdown();
        // });

        // Uncomment the following lines to handle update logic yourself.
        // updater.OnCheckForUpdate(args =>
        // {
        //     switch (args.Error)
        //     {
        //         case null when args.IsUpdateAvailable:
        //         {
        //             MessageBoxResult messageBoxResult;
        //             if (args.Mandatory.Value)
        //             {
        //                 messageBoxResult =
        //                     MessageBox.Show(
        //                         $"There is new version {args.CurrentVersion} available. You are using version {args.InstalledVersion}. This is a required update. Press OK to begin updating the application.",
        //                         "Update Available",
        //                         MessageBoxButton.OK,
        //                         MessageBoxImage.Information);
        //             }
        //             else
        //             {
        //                 messageBoxResult =
        //                     MessageBox.Show(
        //                         $@"There is new version {args.CurrentVersion} available. You are using version {args.InstalledVersion}. Do you want to update the application now?",
        //                         @"Update Available",
        //                         MessageBoxButton.YesNo,
        //                         MessageBoxImage.Question);
        //             }
        //
        //             if (messageBoxResult.Equals(MessageBoxResult.OK) || messageBoxResult.Equals(MessageBoxResult.Yes))
        //             {
        //                 try
        //                 {
        //                     if (updater.DownloadUpdate(args))
        //                     {
        //                         Application.Current.Shutdown();
        //                     }
        //                 }
        //                 catch (Exception exception)
        //                 {
        //                     MessageBox.Show(exception.Message, exception.GetType().ToString(), MessageBoxButton.OK,
        //                         MessageBoxImage.Error);
        //                 }
        //             }
        //
        //             break;
        //         }
        //         case null:
        //             MessageBox.Show(@"There is no update available please try again later.", @"No update available",
        //                 MessageBoxButton.OK, MessageBoxImage.Information);
        //             break;
        //         case WebException:
        //             MessageBox.Show(
        //                 @"There is a problem reaching update server. Please check your internet connection and try again later.",
        //                 @"Update Check Failed", MessageBoxButton.OK, MessageBoxImage.Error);
        //             break;
        //         default:
        //             MessageBox.Show(args.Error.Message,
        //                 args.Error.GetType().ToString(), MessageBoxButton.OK,
        //                 MessageBoxImage.Error);
        //             break;
        //     }
        // });

        // Uncomment the following lines if you want to use XML and an update file served only through Proxy.
        // var proxy = new WebProxy("local-proxy-IP:8080", true) {Credentials = new NetworkCredential("domain\\user", "password")};
        // updater.WithProxy(proxy);

        // Uncomment the following lines to periodically check for updates.
        // var timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(2) };
        // timer.Tick += delegate { updater.Start(); };
        // timer.Start();

        // Uncomment the following lines to provide basic authentication credentials needed to access update resources.
        // var basicAuthentication = new BasicAuthentication("myUserName", "myPassword");
        // updater.WithAppCastAuthentication(basicAuthentication)
        //     .WithDownloadAuthentication(basicAuthentication)
        //     .WithChangelogAuthentication(basicAuthentication);

        // Uncomment the following line to enable forced updates.
        // updater.AsMandatory(Mode.Forced);

        // Uncomment the following line to change AutoUpdater notification window size.
        // updater.WithUpdateDialogSize(new System.Drawing.Size(800, 600));

        // Uncomment the following lines if you want to persist Remind Later and Skip values in a json file instead of a registry.
        // string jsonPath = Path.Combine(Environment.CurrentDirectory, "settings.json");
        // updater.WithStorage(new JsonFileStorage(jsonPath));

        // Uncomment the following lines if you want to change the update zip extraction path. This only works when you use a zip file as an update file.
        // var currentDirectory = new DirectoryInfo(Environment.CurrentDirectory);
        // if (currentDirectory.Parent != null)
        // {
        //    updater.WithInstallationPath(currentDirectory.Parent.FullName);
        // }

        // To wait until the check is done, make this handler async and replace updater.Start() at the end with the following line.
        // await updater.StartAsync();

        // Uncomment the following line if you want to assign an installed version manually and don't want to rely on the library to determine the installed version from assembly.
        // updater.WithInstalledVersion(new Version("2.0.0.1"));

        // Uncomment the following line if you want to clear the application directory before the update zip is extracted. This only works when you use a zip file as an update file.
        // updater.WithoutOldFiles();

        // Uncomment the following line if you want to set the User Agent for the web requests.
        updater.WithUserAgent("AutoUpdater.NET");

        // Uncomment the following line if you want to execute a different executable after the update. This only works when you use a zip file as an update file.
        // updater.WithExecutablePath("bin/AutoUpdaterSample.exe");

        // Uncomment following line to set this window as owner of the all dialogs initiated by AutoUpdater.
        updater.WithOwner(this);

        // Uncomment the following line to set TopMost to true for all updater dialogs. It is necessary to do this if TopMost is set to true in your form or window.
        updater.WithTopMostDialogs();

        // Uncomment following line to change the Icon shown on the updater dialog.
        updater.WithIcon(Resource.Icon);

        // Uncomment the following line to accept only XML files signed with your private key, using the public key from AppCastSigner.
        updater.WithPublicKey(
            "BThdwiGUsKO/4O3mbhDzFUWtiasNSaqIJwFzYL2mIgR079DX/fb0GqCnOFtOFa6OQ20GBy6MrjqEn+o38Riepl9DHCG3/RoM3uYuD+ZOh3cRac3UmDxtIZXN/PH+OKaQ");

        // Uncomment the following lines to ask the user whether to trust a server certificate that Windows doesn't trust, such as a self-signed one.
        // The user's answer is remembered, so the update download doesn't ask again for the same certificate.
        var trustedThumbprints = new HashSet<string>();
        updater.OnCertificateValidation((uri, certificate, chain, errors) =>
        {
            if (errors == SslPolicyErrors.None)
            {
                return true;
            }

            if (certificate == null)
            {
                return false;
            }

            // The callback runs on a background thread, so the message box is shown on the UI thread, owned by this window.
            // This would deadlock if the UI thread blocked on StartAsync with Wait or Result, as it then waits for the download.
            return Dispatcher.Invoke(() =>
            {
                if (trustedThumbprints.Contains(certificate.Thumbprint))
                {
                    return true;
                }

                var problems = new List<string>();
                if (errors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch))
                {
                    problems.Add($"The certificate isn't issued for {uri.Host}.");
                }

                if (errors.HasFlag(SslPolicyErrors.RemoteCertificateChainErrors) && chain != null)
                {
                    problems.AddRange(chain.ChainStatus.Select(status => status.StatusInformation.Trim()));
                }

                string hostNames = string.Join(", ", certificate.Extensions
                    .OfType<X509SubjectAlternativeNameExtension>()
                    .SelectMany(extension => extension.EnumerateDnsNames()));

                MessageBoxResult result = MessageBox.Show(this,
                    $"""
                     The server at {uri.Host} uses a certificate that Windows doesn't trust.

                     {string.Join(Environment.NewLine, problems)}

                     Issued to: {certificate.GetNameInfo(X509NameType.SimpleName, false)}
                     Host names: {hostNames}
                     Issued by: {certificate.GetNameInfo(X509NameType.SimpleName, true)}
                     Valid: {certificate.NotBefore:d} to {certificate.NotAfter:d}
                     Thumbprint: {certificate.Thumbprint}

                     Do you want to trust this certificate?
                     """,
                    "Untrusted Server Certificate", MessageBoxButton.YesNo, MessageBoxImage.Warning,
                    MessageBoxResult.No);

                if (result == MessageBoxResult.Yes)
                {
                    trustedThumbprints.Add(certificate.Thumbprint);
                    return true;
                }

                return false;
            });
        });

        updater.Start();
    }
}