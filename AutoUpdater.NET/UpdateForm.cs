using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using AutoUpdaterDotNET.Properties;
using Microsoft.Web.WebView2.Core;
using Microsoft.Win32;
using static System.Reflection.Assembly;

namespace AutoUpdaterDotNET;

internal sealed partial class UpdateForm : Form
{
    private readonly UpdateInfoEventArgs _args;

    public UpdateForm(UpdateInfoEventArgs args)
    {
        _args = args;
        InitializeComponent();
        InitializeBrowserControl();
        TopMost = AutoUpdater.TopMost;

        if (AutoUpdater.Icon != null)
        {
            pictureBoxIcon.Image = AutoUpdater.Icon;
            Icon = Utils.CreateIcon(AutoUpdater.Icon);
        }

        buttonSkip.Visible = AutoUpdater.ShowSkipButton;
        buttonRemindLater.Visible = AutoUpdater.ShowRemindLaterButton;
        var resources = new ComponentResourceManager(typeof(UpdateForm));
        // The key is an interpolated string because Rider reports the plain "$this.Text" literal as ambiguous.
        Text = string.Format(resources.GetString($"$this.Text", CultureInfo.CurrentCulture)!,
            AutoUpdater.AppTitle, _args.CurrentVersion);
        labelUpdate.Text = string.Format(
            resources.GetString($"{nameof(labelUpdate)}.Text", CultureInfo.CurrentCulture)!,
            AutoUpdater.AppTitle
        );
        labelDescription.Text =
            string.Format(resources.GetString($"{nameof(labelDescription)}.Text", CultureInfo.CurrentCulture)!,
                AutoUpdater.AppTitle, _args.CurrentVersion, _args.InstalledVersion);

        if (AutoUpdater.Mandatory && AutoUpdater.UpdateMode == Mode.Forced)
        {
            ControlBox = false;
        }
    }

    private async void InitializeBrowserControl()
    {
        try
        {
            if (string.IsNullOrEmpty(_args.ChangelogURL))
            {
                int reduceHeight = labelReleaseNotes.Height + webBrowser.Height;
                labelReleaseNotes.Hide();
                webBrowser.Hide();
                webView2.Hide();
                Height -= reduceHeight;
            }
            else
            {
                var webView2RuntimeFound = false;
                try
                {
                    string availableBrowserVersion = CoreWebView2Environment.GetAvailableBrowserVersionString(null);
                    var requiredMinBrowserVersion = "86.0.616.0";
                    if (!string.IsNullOrEmpty(availableBrowserVersion)
                        && CoreWebView2Environment.CompareBrowserVersions(availableBrowserVersion,
                            requiredMinBrowserVersion) >= 0)
                    {
                        webView2RuntimeFound = true;
                    }
                }
                catch (Exception)
                {
                    // ignored
                }

                if (webView2RuntimeFound)
                {
                    webBrowser.Hide();
                    webView2.CoreWebView2InitializationCompleted += WebView_CoreWebView2InitializationCompleted;
                    // https://github.com/MicrosoftEdge/WebView2Feedback/issues/3327
                    var options = new CoreWebView2EnvironmentOptions();
                    if (Uri.TryCreate(_args.ChangelogURL, UriKind.Absolute, out Uri uri))
                    {
                        options.AdditionalBrowserArguments = $"--auth-server-allowlist={uri.Host}";
                    }

                    // Each app gets its own folder. WebView2 refuses a folder that a running app opened with different
                    // browser arguments, and clearing the browsing data would also clear the other app's data.
                    string exePath = Application.ExecutablePath;

                    // Apps can share an exe name, so a hash of the exe's path tells them apart. The hash ignores case,
                    // as Windows paths do.
                    using var sha256 = SHA256.Create();
                    byte[] hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(exePath.ToUpperInvariant()));
                    string pathHash = BitConverter.ToString(hash, 0, 8).Replace("-", string.Empty);
                    string userDataFolder = Path.Combine(Path.GetTempPath(), "AutoUpdater.NET",
                        $"{Path.GetFileNameWithoutExtension(exePath)}-{pathHash}");

                    await webView2.EnsureCoreWebView2Async(
                        await CoreWebView2Environment.CreateAsync(null, userDataFolder, options)
                    );
                }
                else
                {
                    UseLatestInternetExplorer();

                    // WebBrowser can only send headers, so NetworkAuthentication can't reach the changelog here.
                    string headers = GetAuthenticationHeaders();
                    if (string.IsNullOrEmpty(headers))
                    {
                        webBrowser.Navigate(_args.ChangelogURL);
                    }
                    else
                    {
                        webBrowser.Navigate(_args.ChangelogURL, "", null, headers);
                    }
                }
            }
        }
        catch (Exception e)
        {
            // Closing the form while WebView2 is still starting aborts its initialization, which isn't an error.
            if (AutoUpdater.ReportErrors && !IsDisposed)
            {
                MessageBox.Show(this, e.Message, e.GetType().ToString(), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    private void WebView_CoreWebView2InitializationCompleted(object sender,
        CoreWebView2InitializationCompletedEventArgs e)
    {
        if (!e.IsSuccess)
        {
            // Closing the form while WebView2 is still starting aborts its initialization, which isn't an error.
            if (AutoUpdater.ReportErrors && !IsDisposed)
            {
                MessageBox.Show(this, e.InitializationException.Message, e.InitializationException.GetType().ToString(),
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            return;
        }

        webView2.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
        webView2.CoreWebView2.Settings.IsStatusBarEnabled = false;
        webView2.CoreWebView2.Settings.AreDevToolsEnabled = Debugger.IsAttached;
        webView2.CoreWebView2.Settings.UserAgent = AutoUpdater.GetUserAgent();
        webView2.CoreWebView2.Profile.ClearBrowsingDataAsync();
        webView2.Show();
        webView2.BringToFront();
        if (AutoUpdater.BasicAuthChangeLog is BasicAuthentication basicAuthentication &&
            Uri.TryCreate(_args.ChangelogURL, UriKind.Absolute, out Uri changelogUri))
        {
            webView2.CoreWebView2.BasicAuthenticationRequested += delegate(
                object _,
                CoreWebView2BasicAuthenticationRequestedEventArgs args)
            {
                // Frames and redirects to other sites can ask for credentials too, so only the changelog's host gets them.
                // IdnHost is compared because .NET Framework treats the Unicode and Punycode forms of a host as different.
                if (Uri.TryCreate(args.Uri, UriKind.Absolute, out Uri requestUri) &&
                    string.Equals(requestUri.IdnHost, changelogUri.IdnHost, StringComparison.OrdinalIgnoreCase))
                {
                    bool sameSchemeAndPort = requestUri.Scheme == changelogUri.Scheme &&
                                             requestUri.Port == changelogUri.Port;

                    // Servers often redirect a plain HTTP changelog URL to HTTPS, which is safe to send credentials to.
                    bool upgradedToHttps = changelogUri.Scheme == Uri.UriSchemeHttp && changelogUri.IsDefaultPort &&
                                           requestUri.Scheme == Uri.UriSchemeHttps && requestUri.IsDefaultPort;

                    if (sameSchemeAndPort || upgradedToHttps)
                    {
                        args.Response.UserName = basicAuthentication.Username;
                        args.Response.Password = basicAuthentication.Password;
                    }
                }
            };
        }

        // BasicAuthentication is answered above. Other authentication, such as CustomAuthentication, only adds
        // headers, so they're sent with the changelog request, as WebBrowser does.
        string headers = AutoUpdater.BasicAuthChangeLog is BasicAuthentication ? null : GetAuthenticationHeaders();
        if (string.IsNullOrEmpty(headers))
        {
            webView2.CoreWebView2.Navigate(_args.ChangelogURL);
        }
        else
        {
            webView2.CoreWebView2.NavigateWithWebResourceRequest(
                webView2.CoreWebView2.Environment.CreateWebResourceRequest(_args.ChangelogURL, "GET", null, headers));
        }
    }

    /// <summary>
    ///     Returns the headers the changelog's authentication adds to a request, separated by CRLF.
    /// </summary>
    private string GetAuthenticationHeaders()
    {
        // On .NET Framework, HttpRequestMessage rejects file and FTP URLs, so those get no headers.
        if (AutoUpdater.BasicAuthChangeLog != null
            && Uri.TryCreate(_args.ChangelogURL, UriKind.Absolute, out Uri changelogUri)
            && (changelogUri.Scheme == Uri.UriSchemeHttp || changelogUri.Scheme == Uri.UriSchemeHttps))
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, changelogUri);
            AutoUpdater.BasicAuthChangeLog.ApplyToRequest(request);
            return string.Join("\r\n",
                request.Headers.Select(header => $"{header.Key}: {string.Join(", ", header.Value)}"));
        }

        return null;
    }

    private void UseLatestInternetExplorer()
    {
        int ieValue = webBrowser.Version.Major switch
        {
            11 => 11001,
            10 => 10001,
            9 => 9999,
            8 => 8888,
            7 => 7000,
            _ => 0
        };

        if (ieValue == 0)
        {
            return;
        }

        try
        {
            using RegistryKey registryKey =
                Registry.CurrentUser.OpenSubKey(
                    @"SOFTWARE\Microsoft\Internet Explorer\Main\FeatureControl\FEATURE_BROWSER_EMULATION",
                    true);
            registryKey?.SetValue(
                Path.GetFileName(Process.GetCurrentProcess().MainModule?.FileName ??
                                 GetEntryAssembly()?.Location ?? Application.ExecutablePath),
                ieValue,
                RegistryValueKind.DWord);
        }
        catch (Exception)
        {
            // ignored
        }
    }

    private void UpdateFormLoad(object sender, EventArgs e)
    {
        var labelSize = new Size(webBrowser.Width, 0);
        labelDescription.MaximumSize = labelUpdate.MaximumSize = labelSize;
    }

    private void ButtonUpdateClick(object sender, EventArgs e)
    {
        if (AutoUpdater.OpenDownloadPage)
        {
            // The Windows shell would just as readily run a file path, a UNC path or another protocol handler, so an
            // unsigned URL is only opened if it leads to a web page or a Store page.
            if (Uri.TryCreate(_args.DownloadURL, UriKind.Absolute, out Uri downloadUri) &&
                (!string.IsNullOrEmpty(AutoUpdater.PublicKey) ||
                 downloadUri.Scheme is "https" or "http" or "ms-windows-store"))
            {
                try
                {
                    Process.Start(new ProcessStartInfo(downloadUri.AbsoluteUri) { UseShellExecute = true });
                    DialogResult = DialogResult.OK;
                    return;
                }
                catch (Win32Exception exception)
                {
                    // A signed URL can use any scheme, so no app may handle it, or its network path may be unreachable.
                    MessageBox.Show(this, exception.Message, exception.GetType().ToString(), MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
            else
            {
                MessageBox.Show(this,
                    string.Format(Resources.InvalidDownloadPageMessage, _args.DownloadURL),
                    Resources.InvalidDownloadPageCaption, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            // Another click would most likely fail the same way, so the form closes. Abort tells ShowUpdateForm not to
            // exit a forced update, because the user would otherwise be locked out until the XML file is fixed.
            DialogResult = DialogResult.Abort;
        }
        else
        {
            if (AutoUpdater.DownloadUpdate(_args))
            {
                DialogResult = DialogResult.OK;
            }
        }
    }

    private void ButtonSkipClick(object sender, EventArgs e)
    {
        AutoUpdater.PersistenceProvider.SetSkippedVersion(new Version(_args.CurrentVersion));
    }

    private void ButtonRemindLaterClick(object sender, EventArgs e)
    {
        if (AutoUpdater.LetUserSelectRemindLater)
        {
            using var remindLaterForm = new RemindLaterForm();
            DialogResult dialogResult = remindLaterForm.ShowDialog(this);

            switch (dialogResult)
            {
                case DialogResult.OK:
                    AutoUpdater.RemindLaterTimeSpan = remindLaterForm.RemindLaterFormat;
                    AutoUpdater.RemindLaterAt = remindLaterForm.RemindLaterAt;
                    break;
                case DialogResult.Abort:
                    ButtonUpdateClick(sender, e);
                    return;
                default:
                    return;
            }
        }

        AutoUpdater.PersistenceProvider.SetSkippedVersion(null);

        DateTime remindLaterDateTime = AutoUpdater.RemindLaterTimeSpan switch
        {
            RemindLaterFormat.Days => DateTime.Now + TimeSpan.FromDays(AutoUpdater.RemindLaterAt),
            RemindLaterFormat.Hours => DateTime.Now + TimeSpan.FromHours(AutoUpdater.RemindLaterAt),
            RemindLaterFormat.Minutes => DateTime.Now + TimeSpan.FromMinutes(AutoUpdater.RemindLaterAt),
            _ => DateTime.Now
        };

        AutoUpdater.PersistenceProvider.SetRemindLater(remindLaterDateTime);
        AutoUpdater.SetTimer(remindLaterDateTime);

        DialogResult = DialogResult.Cancel;
    }

    private void UpdateForm_FormClosed(object sender, FormClosedEventArgs e)
    {
        AutoUpdater.Running = false;
    }
}