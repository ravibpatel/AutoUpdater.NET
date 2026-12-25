# ![AutoUpdater.NET](https://raw.githubusercontent.com/ravibpatel/AutoUpdater.NET/b15a8fbf5863902ec28a2adfb04829dd75dba226/Logo/Horizontal.png)

[![Build](https://github.com/ravibpatel/AutoUpdater.NET/actions/workflows/build.yml/badge.svg)](https://github.com/ravibpatel/AutoUpdater.NET/actions/workflows/build.yml)

AutoUpdater.NET is a class library that allows .NET developers to easily add auto-update functionality to their classic
desktop application projects.

## The NuGet Package  [![NuGet](https://img.shields.io/nuget/v/Autoupdater.NET.Official.svg)](https://www.nuget.org/packages/Autoupdater.NET.Official/) [![NuGet](https://img.shields.io/nuget/dt/Autoupdater.NET.Official.svg)](https://www.nuget.org/packages/Autoupdater.NET.Official/)

````powershell
PM> Install-Package Autoupdater.NET.Official
````

## Supported .NET versions

* .NET Framework 4.7.2 or above
* .NET Core 3.1
* .NET 5.0 or above

## Supported Windows versions

* Windows 8 or above
* Windows versions before Windows 10 version 1607 need .NET Framework 4.6.2 or above installed for ZipExtractor to work.
  You can use the installer instead of a zip file as an update file to avoid this issue.

This library only works for WinForms or WPF application projects.

## How it works

AutoUpdater.NET downloads the XML file containing update information from your server. It uses this XML file to get the
information about the latest version of the software. If the latest version of the software is greater than the current
version of the software installed on the User's PC, then AutoUpdater.NET shows an update dialog to the user. If they
press the update button to update the software, then it downloads the update file (Installer) from URL provided in the
XML file and executes the installer file it just downloaded. It is the job of the installer after this point to carry
out the update. If you provide zip file URL instead of installer, then AutoUpdater.NET will extract the contents of the
zip file to the application directory.

## Using the code

### XML file

AutoUpdater.NET uses an XML file located on a server to get the release information about the latest version of the
software. You need to create an XML file like below, and then you need to upload it to your server.

````xml
<?xml version="1.0" encoding="UTF-8"?>
<item>
  <version>2.0.0.0</version>
  <url>https://rbsoft.org/downloads/AutoUpdaterTest.zip</url>
  <changelog>https://github.com/ravibpatel/AutoUpdater.NET/releases</changelog>
  <mandatory>false</mandatory>
</item>
````

There are two things you need to provide in an XML file, as you can see above.

* version (Required): You need to provide the latest version of the application between version tags. Version should be
  in X.X.X.X format.
* url (Required): You need to provide the URL of the latest version installer file or zip file between url tags.
  AutoUpdater.NET downloads the file provided here and installs it when the user presses the Update button. The file can
  be an exe or MSI installer, or a zip file. This URL and the changelog URL can also be relative to the URL of the XML
  file. If the file name contains `#`, write it as `%23`, and write a `%` followed by two hex digits as `%25`.
* changelog (Optional): You need to provide the URL to the change log of your application between changelog tags. If you
  don't provide the URL of the changelog, then the update dialog won't show the change log. The changelog is loaded by
  WebView2 in its own process (`msedgewebview2.exe`) when the runtime is installed. So if the URL uses a custom port and
  the changelog doesn't load, check that your firewall also allows WebView2 to connect to that port.
* mandatory (Optional): You can set this to true if you don't want the user to skip this version. This will ignore
  Remind Later and Skip options and hide both Skip and Remind Later buttons on the update dialog.
    * mode (Attribute, Optional): You can provide a mode attribute on a mandatory element to change the behavior of the
      mandatory flag. If you provide "1" as the value of the mode attribute, then it will also hide the Close button on
      the update dialog. If you provide "2" as the value of the mode attribute, then it will skip the update dialog and
      start downloading and updating the application automatically.

      ````xml
      <mandatory mode="2">true</mandatory>
      ````

    * minVersion (Attribute, Optional): You can also provide minVersion attribute on a mandatory element. When you
      provide it, the Mandatory option will be triggered only if the installed version of the app is less than the
      minimum version you specified here.

      ````xml
      <mandatory minVersion="1.2.0.0">true</mandatory>
      ````

* executable (Optional): You can provide the path of the executable if it was changed in the update. It must be relative
  to the installation directory of the application and stay inside it, absolute paths and paths that lead outside of it
  are not launched. For example, if the new executable is located inside the bin folder of the installation directory,
  then you should provide it as shown below. This is only used when the update file is a zip file.

  ````xml
  <executable>bin\AutoUpdaterTest.exe</executable>
  ````

* args (Optional): You can provide command line arguments for Installer between this tag. You can include %path% with
  your command line arguments, it will be replaced by the path of the directory where the currently executing
  application resides. This is ignored when the update file is a zip file.
* checksum (Optional): You can provide the checksum for the update file between this tag. If you do this,
  AutoUpdater.NET will compare the checksum of the downloaded file before executing the update process to check the
  integrity of the file. You can provide an algorithm attribute in the checksum tag to specify which algorithm should be
  used to generate the checksum of the downloaded file. Currently, MD5, SHA1, SHA256, SHA384, and SHA512 are supported.
  Without the attribute, AutoUpdater.NET picks the algorithm from the checksum's length. Versions before 1.10.0 use MD5
  instead, so set the attribute if older versions of your app read the file. Use SHA256 or stronger, as MD5 and SHA1 are
  no longer safe. On Windows with FIPS mode on, .NET Framework apps can't check MD5 checksums at all.

  ````xml
  <checksum algorithm="SHA512">Update file Checksum</checksum>
  ````

You can use AppCastSigner, described below, to create and sign the XML file.

### Sign the XML file

Anyone who can change your XML file, for example on a hacked server or over plain HTTP, can make your app download and
run a different file. To prevent this, sign the XML file with AppCastSigner and give your app the public key.

1. Download AppCastSigner from the [releases](https://github.com/ravibpatel/AutoUpdater.NET/releases). It's a single exe
   for 64-bit Windows and doesn't need .NET installed.
2. Fill in the update information and select the update file, so AppCastSigner can compute its checksum.
3. Click **Save** on the toolbar and choose to sign the file. The first time, click **New...** next to the private key,
   choose a password and save the key pair. Keep the private key and its password safe and backed up: anyone who has
   both can sign updates for your app, and installed copies of your app only accept files signed with this key.
4. Click **Sign** and save the file. Then click **Copy** to copy the public key, and pass it to WithPublicKey.

   ````csharp
   await AutoUpdater.Create("https://rbsoft.org/updates/AutoUpdaterTest.xml")
       .WithPublicKey("UF+8HpO8K3anta/C84DKSpZFRV47UnkbhD8yXDLH7p61yBcfQQXSWNjToM4j1Wtb6gWcfvZ013LHEWzfUX6vT/2Qi0AXZIHJfe0MMQO7HMbD1hcSZk+jhxpO62HgA1zO")
       .StartAsync();
   ````

5. Upload the file without changing it, as any edit breaks the signature. Only line endings may change, for example when
   Git converts them. For the next release, click **Open**, change the update information, select the new update file
   and click **Save** again.

AppCastSigner adds the signature as an XML comment on the last line of the file.

* Use a separate key for each app, so the XML file of one app can't be served to another.
* Always use SHA256, SHA384 or SHA512 for signed files. AutoUpdater.NET also accepts MD5 and SHA1, but anyone who can
  create a file with the same MD5 or SHA1 checksum can replace your update file without breaking the signature.
* With a public key, the XML file must have a checksum, as the signature covers the update file only through it. Only
  WithManualDownload works without one, and `Mode.ForcedDownload` ignores WithManualDownload, so it needs a checksum
  too.
* A signature doesn't expire, so anyone who can change your XML file can still serve an older signed one to hide a newer
  update. Serve the XML file over HTTPS to prevent this on the network.
* Apps that don't use WithPublicKey read a signed XML file as before, as the signature line is an XML comment, so you
  can start signing before every installed copy checks it.
* If you parse a JSON file with OnParseUpdateInfo, sign it with **Sign existing**. AutoUpdater.NET checks the signature
  and removes the signature line before it passes the file to your handler. Unlike XML, a signed JSON file can only be
  read by apps that use WithPublicKey.

### Sign the XML file from the command line

AppCastSigner.Cli creates keys and signs files like AppCastSigner, but without a window, so build scripts, CI and AI
agents can use it. It's in the same zip as AppCastSigner. Run `.\AppCastSigner.Cli --help` to see all its options.

````powershell
# The password is read from here, so it stays out of command lines and logs.
$env:APPCASTSIGNER_PASSWORD = "your password"

# Once: create the key pair. The public key is saved next to it, as AppCast.public.txt.
.\AppCastSigner.Cli --create-key AppCast.private.pem

# For each release: update the XML file, then sign it.
.\AppCastSigner.Cli --sign AppCast.xml --key AppCast.private.pem
````

`--sign` signs the file as it is, so set the update file's checksum first. You can get it with
`(Get-FileHash <update file> -Algorithm SHA512).Hash`.

Where AppCastSigner asks a question, such as for a file without a checksum or an existing key, AppCastSigner.Cli asks at
the terminal. Without a terminal, as in CI, the answer is no, and `--force` answers yes.

A scheduled task can have a hidden console, where a question waits forever, so redirect its input from NUL:
`cmd /c "AppCastSigner.Cli --sign AppCast.xml --key AppCast.private.pem < NUL"`.

To let an AI agent sign your releases, set `APPCASTSIGNER_PASSWORD` in the environment the agent starts in. The agent
can still read the variable and the private key, so only do this with an agent you'd trust to sign your updates. Add
instructions like these to your project's `AGENTS.md` or `CLAUDE.md`:

````markdown
## Releasing an update

- In AppCast.xml, set `<version>`, `<url>` and `<checksum algorithm="SHA512">` for the new release. Get the
  checksum with `(Get-FileHash <update file> -Algorithm SHA512).Hash`.
- Sign AppCast.xml with `<folder>\AppCastSigner.Cli --sign AppCast.xml --key <path>\AppCast.private.pem`. The
  password is in APPCASTSIGNER_PASSWORD. Don't ask for it or put it on the command line.
- Don't add --force. If AppCastSigner.Cli refuses to sign, fix AppCast.xml or ask me.
- Never create, replace or delete AppCast.private.pem.
- Upload AppCast.xml without changing it after signing.
````

### Adding one line to make it work

After you are done creating and uploading the XML file, it is straightforward to add an auto-update functionality to
your application.

First, you need to add the following line at the top of your form.

````csharp
using AutoUpdaterDotNET;
````

Now you need to add the following line to the Load event of your main form, or to the Loaded event of your main window
in WPF. Make the event handler async, so it can await the check. If you don't like to check for update when the
application starts, then you can create a Check for update button and add this line to its Click event.

````csharp
private async void MainForm_Load(object sender, EventArgs e)
{
    await AutoUpdater.Create("https://rbsoft.org/updates/AutoUpdaterTest.xml").StartAsync();
}
````

The Create method of AutoUpdater class takes the URL of the XML file you uploaded to the server as a parameter, and the
StartAsync method checks for updates. The app keeps responding during the check, and the `await` completes when the
check is done and any update dialog it opened is closed.

> StartAsync and Start should be called from the UI thread.
>
> Set the options below on the builder that Create returns, before you call StartAsync.

### Current version detection

AutoUpdater.NET uses the assembly version to determine the current version of the application. You can set it with the
`Version` tag in your project file (.csproj or .vbproj).

````xml
<PropertyGroup>
  <Version>1.2.0.0</Version>
</PropertyGroup>
````

If a project also sets `<AssemblyVersion>`, that value overrides `<Version>`.

If your .NET Framework project uses the old project format, then set it in AssemblyInfo.cs instead.

````csharp
[assembly: AssemblyVersion("1.2.0.0")]
````

The version specified in the XML file should be higher than the assembly version to trigger the update.

The app in the update file must have the same version as the XML file, or the update is offered again after it's
installed. In a zip file, put the app's files at the root and not inside a folder, as AutoUpdater.NET keeps the folder
structure when it extracts them.

If you want to provide your own Assembly, then you can do it by passing it to the StartAsync method as shown below.

````csharp
await AutoUpdater.Create("https://rbsoft.org/updates/AutoUpdaterTest.xml").StartAsync(myAssembly);
````

### Migrating from the static fields

Versions before 1.10.0 are set up with static fields, such as `AutoUpdater.AppTitle = "My App";`, and started with
`AutoUpdater.Start(url)`. These still work, but they are obsolete, so the compiler warns about them. Each field has a
builder method of the same name with a `With` prefix, such as `WithAppTitle("My App")`, except for these:

| Static member                                                      | Builder method                                       |
|--------------------------------------------------------------------|------------------------------------------------------|
| `AppCastURL`, `Start(url)`                                         | `AutoUpdater.Create(url)`, then `await StartAsync()` |
| `Start(url, ftpCredentials)`                                       | `WithFtpCredentials(ftpCredentials)`                 |
| `BasicAuthXML`                                                     | `WithAppCastAuthentication(authentication)`          |
| `BasicAuthDownload`                                                | `WithDownloadAuthentication(authentication)`         |
| `BasicAuthChangeLog`                                               | `WithChangelogAuthentication(authentication)`        |
| `HttpUserAgent`                                                    | `WithUserAgent(userAgent)`                           |
| `ReportErrors`                                                     | `WithErrorReporting()`                               |
| `TopMost`                                                          | `WithTopMostDialogs()`                               |
| `ClearAppDirectory`                                                | `WithoutOldFiles()`                                  |
| `Synchronous`                                                      | `Start()`                                            |
| `OpenDownloadPage`                                                 | `WithManualDownload()`                               |
| `PersistenceProvider`                                              | `WithStorage(storage)`                               |
| `Mandatory`, `UpdateMode`                                          | `AsMandatory(updateMode)`                            |
| `LetUserSelectRemindLater`, `RemindLaterAt`, `RemindLaterTimeSpan` | `WithRemindLater(interval)`                          |
| `RunUpdateAsAdmin = false`                                         | `WithoutAdminRights()`                               |
| `ShowSkipButton = false`                                           | `WithoutSkipButton()`                                |
| `ShowRemindLaterButton = false`                                    | `WithoutRemindLaterButton()`                         |
| `UpdateFormSize`                                                   | `WithUpdateDialogSize(size)`                         |
| `SetOwner(owner)`                                                  | `WithOwner(owner)`                                   |
| `ApplicationExitEvent`                                             | `OnApplicationExit(handler)`                         |
| `CheckForUpdateEvent`                                              | `OnCheckForUpdate(handler)`                          |
| `ParseUpdateInfoEvent`                                             | `OnParseUpdateInfo(handler)`                         |
| `DownloadUpdate(args)`                                             | `DownloadUpdate(args)` on the builder                |
| `ShowUpdateForm(args)`                                             | `ShowUpdateDialog(args)` on the builder              |

A check no longer changes the static fields, and a builder starts each check from the options you set on it. So after an
XML file makes an update mandatory, later checks follow the XML file again instead of staying mandatory.
`AutoUpdater.Start` also reads the static fields only once, when you call it, so set them all before that. If your
`CheckForUpdateEvent` handler changes a field, such as `AutoUpdater.InstallationPath`, before it calls
`AutoUpdater.DownloadUpdate`, that change has no effect until the next check.

`IPersistenceProvider`, `RegistryPersistenceProvider` and `JsonFilePersistenceProvider` are renamed to
`IUpdaterStorage`, `RegistryStorage` and `JsonFileStorage`. The old names still work but are obsolete. If your own
provider implements the interface's methods explicitly, such as `Version IPersistenceProvider.GetSkippedVersion()`, name
`IUpdaterStorage` there instead.

## Configuration Options

Each option is a method of the builder that AutoUpdater.Create returns, so you can chain the options you need before you
call StartAsync.

````csharp
await AutoUpdater.Create("https://rbsoft.org/updates/AutoUpdaterTest.xml")
    .WithErrorReporting()
    .WithoutSkipButton()
    .StartAsync();
````

The examples below call each option on a builder stored in `updater`.

### Provide the installed version manually

If you don't want AutoUpdater.NET to determine the installed version from assembly, then you can provide your own
version with WithInstalledVersion as shown below.

````csharp
updater.WithInstalledVersion(new Version("1.2.0.0"));
````

### Download Update file and XML using FTP

If you like to use ftp XML URL to check for updates or download the update file, then you can provide your FTP
credentials with WithFtpCredentials as shown below.

````csharp
await AutoUpdater.Create("ftp://rbsoft.org/updates/AutoUpdaterTest.xml")
    .WithFtpCredentials(new NetworkCredential("FtpUserName", "FtpPassword"))
    .StartAsync();
````

If you are using FTP download URL in the XML file, then credentials provided here will be used to authenticate the
request. FTP connections don't use the [Proxy](#proxy-server) setting.

For FTPS, use an `ftps://` URL for implicit TLS, which connects on port 990, or an `ftpes://` URL for explicit TLS,
which connects on port 21 and then switches to TLS. The server's certificate must be valid for the host name in the URL.

### Check synchronously

If you can't await StartAsync, such as in a method that can't be async, then call Start instead. It returns at the same
point, when the check is done and any update dialog it opened is closed, but the app doesn't respond while the XML file
downloads. Don't block on StartAsync with Wait or Result instead, as that would deadlock on the UI thread.

````csharp
updater.Start();
````

### Disable Skip Button

If you don't want to show the Skip button on the update dialog, then just add the following line with the above code.

````csharp
updater.WithoutSkipButton();
````

### Disable Remind Later Button

If you don't want to show the Remind Later button on the update dialog, then just add the following line with the above
code.

````csharp
updater.WithoutRemindLaterButton();
````

### Ignore previous Remind Later or Skip settings

If you want to ignore previously set Remind Later and Skip settings, then you can call AsMandatory. It will also hide
the Skip and Remind Later button. If you call AsMandatory in code, then the value of Mandatory in your XML file will be
ignored.

````csharp
updater.AsMandatory();
````

### Forced updates

You can enable forced updates by passing `Mode.Forced` or `Mode.ForcedDownload` to AsMandatory. `Mode.Forced` option
will hide Remind Later, Skip, and Close buttons on the standard update dialog. `Mode.ForcedDownload` option will skip
the standard update dialog and start downloading and updating the application without user interaction.
`Mode.ForcedDownload` option will also ignore WithManualDownload.

````csharp
updater.AsMandatory(Mode.Forced);
````

With `Mode.ForcedDownload`, the app closes even if the update can't be downloaded or installed, so users can't use it
until the update succeeds.

### Basic Authentication

You can provide Basic Authentication for XML, update file, and Change Log as shown in the below code.

````csharp
BasicAuthentication basicAuthentication = new BasicAuthentication("myUserName", "myPassword");
updater.WithAppCastAuthentication(basicAuthentication)
    .WithDownloadAuthentication(basicAuthentication)
    .WithChangelogAuthentication(basicAuthentication);
````

If your server uses Windows authentication, then use NetworkAuthentication instead. For any other scheme, such as a
bearer token, pass the whole value of the Authorization header to CustomAuthentication.

````csharp
updater.WithAppCastAuthentication(new NetworkAuthentication("myUserName", "myPassword"));
updater.WithDownloadAuthentication(new CustomAuthentication("Bearer myToken"));
````

NetworkAuthentication doesn't work for the changelog.

### Set User-Agent for http web requests

Set the User-Agent string to be used for HTTP web requests so you can differentiate them in your web server request
logs.

````csharp
updater.WithUserAgent("AutoUpdater");
````

### Enable Error Reporting

You can turn on error reporting by adding the below code. If you do this, AutoUpdater.NET will show an error message if
there is no update available or if it can't get to the XML file from the web server.

````csharp
updater.WithErrorReporting();
````

### Run the update process without Administrator privileges

If your application doesn't need administrator privileges to replace the old version, then you can call
WithoutAdminRights.

````csharp
updater.WithoutAdminRights();
````

You should do this if your application is installed in a folder the user can write to, such as a per-user install under
%LocalAppData%. The update doesn't need administrator privileges there, and elevating lets other programs that can write
to that folder redirect the elevated writes.

### Open Download Page

If you don't want to download the latest version of the application and just want to open the URL between url tags of
your XML file, then you need to add the following line with the above code.

````csharp
updater.WithManualDownload();
````

This kind of scenario is useful if you want to show some information to users before they download the latest version of
the application.

Without a public key, AutoUpdater.NET only opens http, https and Microsoft Store (`ms-windows-store:`) URLs. When
you [sign the XML file](#sign-the-xml-file), it opens any URL, such as a path on a network share. If it doesn't open the
URL, it shows an error and closes the update dialog without exiting your app, even for a `Mode.Forced` update.

### Remind Later

If you don't want users to select Remind Later time when they press the Remind Later button of the update dialog, then
you need to add the following line with the above code.

````csharp
updater.WithRemindLater(TimeSpan.FromDays(2));
````

In the above example, when a user presses the Remind Later button of the update dialog, it will remind the user for
update after 2 days.

### Proxy Server

If your XML and Update file can only be used from a certain Proxy Server, then you can use the following settings to
tell AutoUpdater.NET to use that proxy. The proxy is used for HTTP and HTTPS URLs, while FTP URLs connect directly.
Currently, if your Changelog URL is also restricted to Proxy server, then you should omit the changelog tag from the XML
file because it is not supported using Proxy Server.

````csharp
var proxy = new WebProxy("ProxyIP:ProxyPort", true)
{
    Credentials = new NetworkCredential("ProxyUserName", "ProxyPassword")
};
updater.WithProxy(proxy);
````

### Accept a custom server certificate

If your HTTPS or FTPS server uses a certificate that Windows doesn't trust, such as a self-signed one, you can decide
yourself whether to accept it. Pass a callback to OnCertificateValidation. It gets the URL being downloaded, the
certificate, its chain and the errors Windows found, and returns true to accept the certificate.

````csharp
updater.OnCertificateValidation((uri, certificate, chain, errors) =>
    errors == SslPolicyErrors.None || certificate?.Thumbprint == "YOUR_CERTIFICATE_THUMBPRINT");
````

Accept only the certificate you expect, as in the example above. Returning true for every certificate lets anyone
between the user and your server pretend to be your server. The changelog shown in the update dialog still uses the
browser's own certificate checks.

The callback runs on a background thread. If it asks the user on the UI thread, such as with Control.Invoke or
Dispatcher.Invoke, then start the check with StartAsync. With Start, the UI thread waits for the XML file to download,
so the callback and the check would wait for each other and the app would hang.

### Specify where to download the update file

You can specify where you want to download the update file with WithDownloadPath as shown below. It will be used for
ZipExtractor too.

````csharp
string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
updater.WithDownloadPath(Path.Combine(localAppData, "MyApp", "Updates"));
````

Don't use a folder that other users of the computer can write to, such as a folder under C:\ProgramData, as the
downloaded installer or ZipExtractor runs from it with administrator privileges unless you call WithoutAdminRights.

### Specify where to extract the zip file containing updated files

If you are using a zip file as an update file, then you can pass the path where your app is installed to
WithInstallationPath. This is only necessary when your installation directory differs from your executable path. Make
sure the directory you specify exists.

For example, if your app runs from a bin folder inside the installation directory, then pass its parent folder as shown
below.

````csharp
updater.WithInstallationPath(new DirectoryInfo(Application.StartupPath).Parent.FullName);
````

If a zip update fails, check ZipExtractor.log. It's in the user's Temp folder, or in the folder you passed to
WithDownloadPath.

### Specify a relative path to the executable you want to execute after the update

If you are using a zip file as an update file, then you can pass a new executable path relative to the installation
directory to WithExecutablePath. This is only necessary if your new executable path differs from the current executable
path. The "executable" value defined in XML takes precedence over this value. Absolute paths and paths that lead outside
the installation directory are not launched.

````csharp
updater.WithExecutablePath("bin\\AutoUpdater.exe");
````

### Clear the application directory before extracting the update file

Sometimes it is necessary to clear previous version files before doing an update. In this case, you can specify whether
to clear the application directory before extracting the update file using the below code.

This empties the whole application folder, including files your app keeps there, such as settings or a database. Keep
those in another folder, such as one under %AppData%.

````csharp
updater.WithoutOldFiles();
````

### Specify the size of the update dialog

You can specify the size of the update dialog by using the below code.

````csharp
updater.WithUpdateDialogSize(new System.Drawing.Size(800, 600));
````

### Change the title shown in the update dialog

The update dialog shows the title of your assembly. If you want to show a different title, then you can set it with
WithAppTitle as shown below.

````csharp
updater.WithAppTitle("My App");
````

The default registry key for the Remind Later and Skip values includes the title, so changing it forgets the values
saved earlier.

### Change the language of the dialogs

The dialogs use the Windows display language if it's supported, and English otherwise. To choose the language yourself,
set CurrentUICulture when your app starts, before you check for updates.

````csharp
CultureInfo.CurrentUICulture = new CultureInfo("fr");
````

Besides English, these languages are supported: Arabic (ar), Brazilian Portuguese (pt-BR), Czech (cs), Danish (da),
Dutch (nl), French (fr), German (de), Italian (it), Japanese (ja-JP), Korean (ko), Latvian (lv), Polish (pl), Portuguese
(pt), Russian (ru), Simplified Chinese (zh), Slovak (sk), Spanish (es), Swedish (sv), Thai (th), Traditional Chinese
(zh-TW) and Turkish (tr).

Use ja-JP for Japanese, because ja alone shows English. The window that extracts a zip update is always in English.

### Change Icon of the update dialog

You can change the icon of the update dialog by using the below code. It assumes that you have an image resource named
Icon in your project. The size of an icon file should be 64x64.

````csharp
updater.WithIcon(Resources.Icon);
````

### Set the owner Form / Window

To ensure the dialogs shown by the auto updater are visible and always focused correctly related to an application Form
or Window, it may be necessary to set an owner. You can assign a Form or WPF Window as the owner by following the
example below.

````csharp
updater.WithOwner(yourMainFormOrWpfWindow);
````

### Set the TopMost property of all updater dialogs

To ensure that the dialogs displayed by the auto updater are always on top, you can call WithTopMostDialogs, as
demonstrated in the code snippet below.

````csharp
updater.WithTopMostDialogs();
````

### Change storage method of Remind Later and Skip options

You can change how AutoUpdater.NET saves the Remind Later and Skip values by passing an IUpdaterStorage to WithStorage.
If you don't provide one, then it will save the values in the Windows registry.

You can use JsonFileStorage instead of the default RegistryStorage as shown below.

````csharp
string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
string folder = Path.Combine(appData, "MyApp");
Directory.CreateDirectory(folder);
updater.WithStorage(new JsonFileStorage(Path.Combine(folder, "updater.json")));
````

You can create your own storage by implementing
the [IUpdaterStorage](https://github.com/ravibpatel/AutoUpdater.NET/blob/master/AutoUpdater.NET/IUpdaterStorage.cs)
interface.

## Check updates frequently

You can call the StartAsync method inside Timer to check for updates frequently. The same builder can start every check.

### WinForms

````csharp
AutoUpdaterBuilder updater = AutoUpdater.Create("https://rbsoft.org/updates/AutoUpdaterTest.xml");
System.Timers.Timer timer = new System.Timers.Timer
{
    Interval = 2 * 60 * 1000,
    SynchronizingObject = this
};
timer.Elapsed += async delegate
{
    await updater.StartAsync();
};
timer.Start();
````

### WPF

````csharp
AutoUpdaterBuilder updater = AutoUpdater.Create("https://rbsoft.org/updates/AutoUpdaterTest.xml");
DispatcherTimer timer = new DispatcherTimer {Interval = TimeSpan.FromMinutes(2)};
timer.Tick += async delegate
{
    await updater.StartAsync();
};
timer.Start();
````

## Handling Application exit logic manually

If you like to handle Application exit logic yourself, then you can pass a handler to OnApplicationExit like below. This
is invaluable if you like to do something before closing the application.

Before your handler is called, AutoUpdater.NET closes any other running copies of your app, and kills those that don't
close within 10 seconds.

````csharp
updater.OnApplicationExit(AutoUpdater_ApplicationExitEvent);

private void AutoUpdater_ApplicationExitEvent()
{
    Text = @"Closing application...";
    Thread.Sleep(5000);
    Application.Exit();
}
````

## Handling updates manually

Sometimes as a developer you need to maintain the look and feel of the entire application similarly, or you need to do
something before update. In this type of scenarios you can handle the updates manually by passing a handler to
OnCheckForUpdate. You can do it by adding the following line with the above code. The handler calls DownloadUpdate or
ShowUpdateDialog on the same builder, so keep the builder in a field, such as `updater`.

````csharp
updater.OnCheckForUpdate(AutoUpdaterOnCheckForUpdateEvent);

private void AutoUpdaterOnCheckForUpdateEvent(UpdateInfoEventArgs args)
{
    if (args.Error == null)
    {
        if (args.IsUpdateAvailable)
        {
            // Uncomment the following lines if you want to show standard update dialog instead.
            // updater.ShowUpdateDialog(args);
            // return;

            bool mandatory = args.Mandatory.Value &&
                             (string.IsNullOrEmpty(args.Mandatory.MinimumVersion) ||
                              args.InstalledVersion < new Version(args.Mandatory.MinimumVersion));
            DialogResult dialogResult;
            if (mandatory)
            {
                dialogResult =
                    MessageBox.Show(
                        $@"There is new version {args.CurrentVersion} available. You are using version {args.InstalledVersion}. This is required update. Press Ok to begin updating the application.", @"Update Available",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
            }
            else
            {
                dialogResult =
                    MessageBox.Show(
                        $@"There is new version {args.CurrentVersion} available. You are using version {
                                args.InstalledVersion
                            }. Do you want to update the application now?", @"Update Available",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information);
            }
    
            if (dialogResult.Equals(DialogResult.Yes) || dialogResult.Equals(DialogResult.OK))
            {
                try
                {
                    if (updater.DownloadUpdate(args))
                    {
                        Application.Exit();
                    }
                }
                catch (Exception exception)
                {
                    MessageBox.Show(exception.Message, exception.GetType().ToString(), MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }
        else
        {
            MessageBox.Show(@"There is no update available please try again later.", @"No update available",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
    else
    {
        if (args.Error is WebException)
        {
            MessageBox.Show(
                @"There is a problem reaching update server. Please check your internet connection and try again later.",
                @"Update Check Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        else
        {
            MessageBox.Show(args.Error.Message,
                args.Error.GetType().ToString(), MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
````

When you do this, it will execute the code in the above handler when the check is done instead of showing the update
dialog.

The handler isn't called for a version the user skipped. If they chose Remind Later, then it's called when the reminder
is due. Call AsMandatory to ignore both choices.

The handler gets an UpdateInfoEventArgs object with the following properties.

* IsUpdateAvailable (bool): If the update is available, then returns true otherwise false.
* DownloadURL (string): The Download URL of the update file.
* ChangelogURL (string): URL of the webpage specifying changes in the new update. This and DownloadURL are returned as
  escaped URLs, so a file or UNC path becomes a `file://` URL. Use `new Uri(url).LocalPath` to get the path back.
* CurrentVersion (string): The newest version of the application available to download.
* InstalledVersion (Version): Version of the application currently installed on the user's PC.
* Mandatory (Mandatory): Shows if the update is required or optional. It has the values from the XML file, so it doesn't
  change when you call AsMandatory.
* ExecutablePath (string): Path of the executable to start after the update, relative to the installation directory.
* InstallerArgs (string): Command line arguments for the installer.
* CheckSum (CheckSum): Checksum of the update file and the algorithm used to generate it.
* Error (Exception): The error that stopped the check, or null when it succeeded. When it's set, the other properties
  aren't filled in.

## Handling parsing logic manually

If you want to use another format instead of XML as an AppCast file, then you need to handle the parsing logic by
passing a handler to OnParseUpdateInfo. You can do it as follows. This example uses the Newtonsoft.Json package.

````csharp
await AutoUpdater.Create("https://rbsoft.org/updates/AutoUpdaterTest.json")
    .OnParseUpdateInfo(AutoUpdaterOnParseUpdateInfoEvent)
    .StartAsync();

private void AutoUpdaterOnParseUpdateInfoEvent(ParseUpdateInfoEventArgs args)
{
    dynamic json = JsonConvert.DeserializeObject(args.RemoteData);
    args.UpdateInfo = new UpdateInfoEventArgs
    {
        CurrentVersion = json.version,
        ChangelogURL = json.changelog,
        DownloadURL = json.url,
        Mandatory = new Mandatory
        {
            Value = json.mandatory.value,
            UpdateMode = json.mandatory.mode,
            MinimumVersion = json.mandatory.minVersion
        },
        CheckSum = new CheckSum
        {
            Value = json.checksum.value,
            HashingAlgorithm = json.checksum.hashingAlgorithm
        }
    };
}
````

If you don't pass an AppCast URL to Create, then DownloadURL and ChangelogURL must be absolute, as there is no URL to resolve them against.

### JSON file used in the Example above

````json
{
   "version":"2.0.0.0",
   "url":"https://rbsoft.org/downloads/AutoUpdaterTest.zip",
   "changelog":"https://github.com/ravibpatel/AutoUpdater.NET/releases",
   "mandatory":{
      "value":true,
      "minVersion": "2.0.0.0",
      "mode":1
   },
   "checksum":{
      "value":"EE26B0DD4AF7E749AA1A8EE3C10AE9923F618980772E473F8819A5D4940E0DB27AC185F8A0E1D5F84F88BC887FD67B143732C304CC5FA9AD8E6F57F50028A8FF",
      "hashingAlgorithm":"SHA512"
   }
}
````

## Steps to build it for further development

You need Visual Studio 2026 with the .NET desktop development workload and the .NET 11 SDK. Run the commands below from
the root of the repository in Developer PowerShell for Visual Studio. They turn off signing, as the signing keys are not
part of the repository.

* Build ZipExtractor first in the "Release" configuration. It creates ZipExtractor.exe in the
  "AutoUpdater.NET/Resources" folder, which AutoUpdater.NET embeds.

  ````powershell
  msbuild ZipExtractor/ZipExtractor.csproj -restore -p:Configuration=Release -p:SignAssembly=false
  ````

* Build AutoUpdater.NET for all supported frameworks.

  ````powershell
  msbuild AutoUpdater.NET/AutoUpdater.NET.csproj -restore -p:Configuration=Release -p:SignAssembly=false
  ````

* If you only need one of the .NET Core 3.1 or above frameworks, then you can use dotnet build instead. It can't build
  the .NET Framework version, as the resource files contain images.

  ````powershell
  dotnet build AutoUpdater.NET -f net11.0-windows -p:SignAssembly=false
  ````

If you build from the Visual Studio IDE, then disable signing in the project properties of both AutoUpdater.NET and
ZipExtractor.
