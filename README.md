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
press the update button to update the software, then It downloads the update file (Installer) from URL provided in the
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
  AutoUpdater.NET downloads the file provided here and installs it when the user presses the Update button.
* changelog (Optional): You need to provide the URL to the change log of your application between changelog tags. If you
  don't provide the URL of the changelog, then the update dialog won't show the change log.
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
  then you should provide it as shown below.

````xml
<executable>bin\AutoUpdaterTest.exe</executable>
````

* args (Optional): You can provide command line arguments for Installer between this tag. You can include %path% with
  your command line arguments, it will be replaced by the path of the directory where the currently executing
  application resides.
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
AutoUpdater.NET then rejects any XML file that isn't signed with your private key.

1. Download AppCastSigner from the [releases](https://github.com/ravibpatel/AutoUpdater.NET/releases). It's a single exe
   for 64-bit Windows and doesn't need .NET installed.
2. Fill in the update information and select the update file, so AppCastSigner can compute its checksum. Keep the
   checksum algorithm at SHA512, or choose SHA256 or SHA384.
3. Click **Save** on the toolbar. AppCastSigner asks whether to sign the file. The first time, click **New...** next to
   the private key, choose a password and save the private key. AppCastSigner saves the public key next to it. Keep the
   private key and its password safe and backed up. Anyone who has both can sign updates for your app, and if you lose
   them, installed copies of your app can't verify new updates.
4. Click **Sign** and save the file. AppCastSigner then shows the public key. Click **Copy** and set it before you call
   the Start method.

   ````csharp
   AutoUpdater.PublicKey = "UF+8HpO8K3anta/C84DKSpZFRV47UnkbhD8yXDLH7p61yBcfQQXSWNjToM4j1Wtb6gWcfvZ013LHEWzfUX6vT/2Qi0AXZIHJfe0MMQO7HMbD1hcSZk+jhxpO62HgA1zO";
   ````

5. Upload the file without changing it, as any edit breaks the signature. Only line endings may change, for example when
   Git converts them. For the next release, click **Open** to load it, change what's new, select the new update file and
   click **Save** to overwrite it.

The signature is an ECDSA P-384 signature on the last line of the file.

````xml
<!-- AutoUpdater.NET signature: KCBT7uo670nDVTBrLl0gkC72JvpF8GM17seyzbI751j55MAq6QHi5Ji/pVuUO7aAlVzJX55bSOKUyTRLIVb21Mmi7WZA0pjp94yudEJhrtLNfCAFQDZyd5tr6GfsIKIK -->
````

* When PublicKey is set, the XML file must have a checksum, as the signature covers the update file only through its
  checksum. Only OpenDownloadPage, which doesn't download the update, works without one. `Mode.ForcedDownload` ignores
  OpenDownloadPage and downloads the update, so it needs a checksum too.
* Save the file as UTF-8. AutoUpdater.NET reads signed files as UTF-8, whatever the XML declaration says.
* Always use a strong checksum algorithm (SHA256, SHA384 or SHA512) for signed files. AutoUpdater.NET also accepts MD5
  and SHA1, but anyone who can create a file with the same MD5 or SHA1 checksum can replace your update file without
  breaking the signature.
* Use a separate key for each app, so the XML file of one app can't be served to another.
* A signature doesn't expire, so anyone who can change your XML file can still serve an older signed one to hide a newer
  update. Serve the XML file over HTTPS to prevent this on the network.
* Apps that don't set PublicKey read a signed XML file as before, as the signature line is an XML comment. You can sign
  your XML file before every installed copy of your app checks the signature.
* If you parse a JSON file with ParseUpdateInfoEvent, sign it with **Sign existing**. AutoUpdater.NET checks the
  signature and removes the signature line before it passes the file to your handler. Unlike XML, a signed JSON file can
  only be read by apps that set PublicKey.

### Sign the XML file from the command line

AppCastSigner.Cli creates keys and signs files like AppCastSigner, but from the command line and without any window, so build scripts, CI and AI agents can use it. It's in the same zip as AppCastSigner and doesn't need .NET installed either. Run it from its folder as `.\AppCastSigner.Cli`, or add the folder to PATH. Run `AppCastSigner.Cli --help` to see all its options.

````powershell
# Set the password once, so it stays out of the command lines below.
$env:APPCASTSIGNER_PASSWORD = "your password"

# Once: create the key pair. Keep the private key and its password safe, as described above.
.\AppCastSigner.Cli --create-key AppCast.private.pem

# For each release: update the XML file, then sign it.
.\AppCastSigner.Cli --sign AppCast.xml --key AppCast.private.pem
````

* `--create-key <private key>` creates a key pair. It saves the private key at the given path, encrypted with the
  password, and the public key next to it, as `AppCast.public.txt` for `AppCast.private.pem`.
* `--sign <file> --key <private key>` signs the file in place, replacing its old signature, and runs the same checks as
  **Sign existing**. It signs the file as it is, so the XML file must already have the checksum of the update file,
  which you can get with `(Get-FileHash <update file> -Algorithm SHA512).Hash`.
* The password comes from `--password`, or from the `APPCASTSIGNER_PASSWORD` environment variable when `--password` isn't given. Use the environment variable where you can, as a password on the command line can show up in process lists, CI logs and an AI agent's conversation.
* Where AppCastSigner shows a Yes/No dialog, AppCastSigner.Cli asks at the terminal. Without a terminal, as in CI and AI agents, the answer is no. A scheduled task can have a hidden console, where the question waits for an answer, so redirect its input from NUL, for example `cmd /c "AppCastSigner.Cli --sign AppCast.xml --key AppCast.private.pem < NUL"`. `--force` answers yes to every question: replacing an existing key with `--create-key`, and signing a file that has no checksum or isn't XML with `--sign`.
* On success, AppCastSigner.Cli prints the public key and exits with 0. Otherwise, it exits with 1 and leaves the file
  as it was. Questions and errors go to standard error.

To let an AI agent sign your releases, set `APPCASTSIGNER_PASSWORD` in the environment the agent starts in, so the password stays out of its command lines and conversation. The agent can still read the variable and the private key, so only do this with an agent you'd trust to sign your updates. Add instructions like these to your project's `AGENTS.md` or `CLAUDE.md`:

````markdown
## Releasing an update

- In AppCast.xml, set `<version>` and `<url>` for the new release, and set `<checksum algorithm="SHA512">` to the
  SHA512 of the update file, from `(Get-FileHash <update file> -Algorithm SHA512).Hash`.
- Sign AppCast.xml with `<folder>\AppCastSigner.Cli --sign AppCast.xml --key <path>\AppCast.private.pem`. The password
  is in the APPCASTSIGNER_PASSWORD environment variable. Don't ask for it or put it on the command line.
- Don't add --force. If AppCastSigner.Cli refuses to sign, fix AppCast.xml or ask me.
- Never create a new key, and never replace or delete AppCast.private.pem. Installed copies of the app only
  accept files signed with it.
- Upload AppCast.xml without changing it after signing, as any edit breaks the signature.
````

### Adding one line to make it work

After you are done creating and uploading the XML file, It is straightforward to add an auto-update functionality to
your application.

First, you need to add the following line at the top of your form.

````csharp
using AutoUpdaterDotNET;
````

Now you need to add the following line to your main form constructor or in Form_Load event. You can add this line
anywhere you like. If you don't like to check for update when the application starts, then you can create a Check for
update button and add this line to the Button_Click event.

````csharp
AutoUpdater.Start("https://rbsoft.org/updates/AutoUpdaterTest.xml");
````

Start method of AutoUpdater class takes the URL of the XML file you uploaded to the server as a parameter.

> AutoUpdater.Start should be called from the UI thread.
>
> Set the options below before you call the Start method.

### Current version detection

AutoUpdater.NET uses Assembly version to determine the current version of the application. You can update it by going to
Properties of the project as shown in the following screenshot.

![How to change assembly version of your .NET application?](https://rbsoft.org/images/assembly-version.png)

The version specified in the XML file should be higher than the Assembly version to trigger the update.

If you want to provide your own Assembly, then you can do it by providing the second argument of the Start method as
shown below.

````csharp
AutoUpdater.Start("https://rbsoft.org/updates/AutoUpdaterTest.xml", myAssembly);
````

## Configuration Options

### Provide the installed version manually

If you don't want AutoUpdater.NET to determine the installed version from assembly, then you can provide your own
version by assigning it to the InstalledVersion field as shown below.

````csharp
AutoUpdater.InstalledVersion = new Version("1.2");
````

### Download Update file and XML using FTP

If you like to use ftp XML URL to check for updates or download the update file, then you can provide your FTP
credentials in the alternative Start method as shown below.

````csharp
AutoUpdater.Start("ftp://rbsoft.org/updates/AutoUpdaterTest.xml", new NetworkCredential("FtpUserName", "FtpPassword"));
````

If you are using FTP download URL in the XML file, then credentials provided here will be used to authenticate the
request. FTP connections don't use the [Proxy](#proxy-server) setting.

For FTPS, use an `ftps://` URL for implicit TLS, which connects on port 990, or an `ftpes://` URL for explicit TLS,
which connects on port 21 and then switches to TLS. The server's certificate must be valid for the host name in the URL.

### Check for updates synchronously

If you want to check for updates synchronously, then set Synchronous to true before starting the update as shown below.

````csharp
AutoUpdater.Synchronous = true;
````

### Disable Skip Button

If you don't want to show the Skip button on the Update form, then just add the following line with the above code.

````csharp
AutoUpdater.ShowSkipButton = false;
````

### Disable Remind Later Button

If you don't want to show the Remind Later button on the Update form, then just add the following line with the above
code.

````csharp
AutoUpdater.ShowRemindLaterButton = false;
````

### Ignore previous Remind Later or Skip settings

If you want to ignore previously set Remind Later and Skip settings, then you can set Mandatory property to true. It
will also hide the Skip and Remind Later button. If you set Mandatory to true in code, then the value of Mandatory in
your XML file will be ignored.

````csharp
AutoUpdater.Mandatory = true;
````

### Forced updates

You can enable forced updates by setting Mandatory property to true and setting UpdateMode to value of `Mode.Forced` or
`Mode.ForcedDownload`. `Mode.Forced` option will hide Remind Later, Skip, and Close buttons on the standard update
dialog. `Mode.ForcedDownload` option will skip the standard update dialog and start downloading and updating the
application without user interaction. `Mode.ForcedDownload` option will also ignore the value of the OpenDownloadPage
flag.

````csharp
AutoUpdater.Mandatory = true;
AutoUpdater.UpdateMode = Mode.Forced;
````

### Basic Authentication

You can provide Basic Authentication for XML, Update a file, and Change Log as shown in the below code.

````csharp
BasicAuthentication basicAuthentication = new BasicAuthentication("myUserName", "myPassword");
AutoUpdater.BasicAuthXML = AutoUpdater.BasicAuthDownload = AutoUpdater.BasicAuthChangeLog = basicAuthentication;
````

### Set User-Agent for http web requests

Set the User-Agent string to be used for HTTP web requests so you can differentiate them in your web server request
logs.

````csharp
AutoUpdater.HttpUserAgent = "AutoUpdater";
````

### Enable Error Reporting

You can turn on error reporting by adding the below code. If you do this, AutoUpdater.NET will show an error message if
there is no update available or if it can't get to the XML file from the web server.

````csharp
AutoUpdater.ReportErrors = true;
````

### Run the update process without Administrator privileges

If your application doesn't need administrator privileges to replace the old version, then you can set RunUpdateAsAdmin
to false.

````csharp
AutoUpdater.RunUpdateAsAdmin = false;
````

You should do this if your application is installed in a folder the user can write to, such as a per-user install under
%LocalAppData%. The update doesn't need administrator privileges there, and elevating lets other programs that can write
to that folder redirect the elevated writes.

### Open Download Page

If you don't want to download the latest version of the application and just want to open the URL between url tags of
your XML file, then you need to add the following line with the above code.

````csharp
AutoUpdater.OpenDownloadPage = true;
````

This kind of scenario is useful if you want to show some information to users before they download the latest version of
the application.

Without PublicKey, AutoUpdater.NET only opens http, https and Microsoft Store (`ms-windows-store:`) URLs. When
you [sign the XML file](#sign-the-xml-file), it opens any URL, such as a path on a network share. If it doesn't open the
URL, it shows an error and closes the update dialog without exiting your app, even for a `Mode.Forced` update.

### Remind Later

If you don't want users to select Remind Later time when they press the Remind Later button of the update dialog, then
you need to add the following lines with the above code.

````csharp
AutoUpdater.LetUserSelectRemindLater = false;
AutoUpdater.RemindLaterTimeSpan = RemindLaterFormat.Days;
AutoUpdater.RemindLaterAt = 2;
````

In the above example, when a user presses the Remind Later button of the update dialog, It will remind the user for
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
AutoUpdater.Proxy = proxy;
````

### Accept a custom server certificate

If your HTTPS or FTPS server uses a certificate that Windows doesn't trust, such as a self-signed one, you can decide
yourself whether to accept it. Set the callback before calling the Start method. It gets the URL being downloaded, the
certificate, its chain and the errors Windows found, and returns true to accept the certificate.

````csharp
AutoUpdater.ServerCertificateValidationCallback = (uri, certificate, chain, errors) =>
    errors == SslPolicyErrors.None || certificate?.Thumbprint == "YOUR_CERTIFICATE_THUMBPRINT";
````

Accept only the certificate you expect, as in the example above. Returning true for every certificate lets anyone
between the user and your server pretend to be your server. The changelog shown in the update dialog still uses the
browser's own certificate checks.

### Specify where to download the update file

You can specify where you want to download the update file by assigning the DownloadPath field as shown below. It will
be used for ZipExtractor too.

````csharp
AutoUpdater.DownloadPath = Application.StartupPath;
````

Don't use a folder that other users of the computer can write to, such as a folder under C:\ProgramData, as the
downloaded installer or ZipExtractor runs from it with administrator privileges when RunUpdateAsAdmin is true.

### Specify where to extract the zip file containing updated files

If you are using a zip file as an update file, then you can set the "InstallationPath" equal to the path where your app
is installed. This is only necessary when your installation directory differs from your executable path. Make sure the
directory you specify exists before assigning it to the InstallationPath field.

````csharp
AutoUpdater.InstallationPath = Application.StartupPath;
````

### Specify a relative path to the executable you want to execute after the update

If you are using a zip file as an update file, then you can set "ExecutablePath" equal to a new executable path relative
to the installation directory. This is only necessary if your new executable path differs from the current executable
path. The "executable" value defined in XML takes precedence over this value. Absolute paths and paths that lead outside
the installation directory are not launched.

````csharp
AutoUpdater.ExecutablePath = "bin\\AutoUpdater.exe";
````

### Clear the application directory before extracting the update file

Sometimes it is necessary to clear previous version files before doing an update. In this case, you can specify whether
to clear the application directory before extracting the update file using the below code.

````csharp
AutoUpdater.ClearAppDirectory = true;
````

### Specify the size of the UpdateForm

You can specify the size of the update form by using the below code.

````csharp
AutoUpdater.UpdateFormSize = new System.Drawing.Size(800, 600);
````

### Change Icon of the UpdateForm

You can change the icon of the update form by using the below code. It assumes that you have an image resource named
Icon in your project. The size of an icon file should be 64x64.

````csharp
AutoUpdater.Icon = Resources.Icon;
````

### Set the owner Form / Window

To ensure the dialogs showed by the auto updater are visible and always focused correctly related to an application Form
or Window, it may be necessary to set an owner. You can assign a Form or WPF Window as the owner by following the
example below.

````csharp
AutoUpdater.SetOwner(yourMainFormOrWpfWindow);
````

### Set the TopMost property of all updater dialogs

To ensure that the dialogs displayed by the auto updater are always on top, you can set the "TopMost" to true, as
demonstrated in the code snippet below.

````csharp
AutoUpdater.TopMost = true;
````

### Change storage method of Remind Later and Skip options

You can change how AutoUpdater.NET saves the Remind Later and Skip values by assigning the PersistenceProvider. If you
don't provide a PersistenceProvider, then it will save the values in the Windows registry.

If you are using .NET 4.0 or above, then you can use JsonFilePersistenceProvider instead of the default
RegistryPersistenceProvider as shown below.

````csharp
string jsonPath = Path.Combine(Environment.CurrentDirectory, "settings.json");
AutoUpdater.PersistenceProvider = new JsonFilePersistenceProvider(jsonPath);
````

You can create your own PersistenceProvider by
implementing [IPersistenceProvider](https://github.com/ravibpatel/AutoUpdater.NET/blob/master/AutoUpdater.NET/IPersistenceProvider.cs)
interface.

## Check updates frequently

You can call the Start method inside Timer to check for updates frequently.

### WinForms

````csharp
System.Timers.Timer timer = new System.Timers.Timer
{
    Interval = 2 * 60 * 1000,
    SynchronizingObject = this
};
timer.Elapsed += delegate
{
    AutoUpdater.Start("https://rbsoft.org/updates/AutoUpdaterTest.xml");
};
timer.Start();
````

### WPF

````csharp
DispatcherTimer timer = new DispatcherTimer {Interval = TimeSpan.FromMinutes(2)};
timer.Tick += delegate
{
    AutoUpdater.Start("https://rbsoft.org/updates/AutoUpdaterTestWPF.xml");
};
timer.Start();
````

## Handling Application exit logic manually

If you like to handle Application exit logic yourself, then you can use ApplicationExitEvent like below. This is
invaluable if you like to do something before closing the application.

````csharp
AutoUpdater.ApplicationExitEvent += AutoUpdater_ApplicationExitEvent;

private void AutoUpdater_ApplicationExitEvent()
{
    Text = @"Closing application...";
    Thread.Sleep(5000);
    Application.Exit();
}
````

## Handling updates manually

Sometimes as a developer you need to maintain the look and feel of the entire application similarly, or you need to do
something before update. In this type of scenarios you can handle the updates manually by subscribing to an event. You
can do it by adding the following line with the above code.

````csharp
AutoUpdater.CheckForUpdateEvent += AutoUpdaterOnCheckForUpdateEvent;

private void AutoUpdaterOnCheckForUpdateEvent(UpdateInfoEventArgs args)
{
    if (args.Error == null)
    {
        if (args.IsUpdateAvailable)
        {
            DialogResult dialogResult;
            if (args.Mandatory.Value)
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
    
            // Uncomment the following line if you want to show standard update dialog instead.
            // AutoUpdater.ShowUpdateForm(args);
    
            if (dialogResult.Equals(DialogResult.Yes) || dialogResult.Equals(DialogResult.OK))
            {
                try
                {
                    if (AutoUpdater.DownloadUpdate(args))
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

When you do this, it will execute the code in the above event when the AutoUpdater.Start method is called instead of
showing the update dialog.

* IsUpdateAvailable (bool): If the update is available, then returns true otherwise false.
* DownloadURL (string): The Download URL of the update file.
* ChangelogURL (string): URL of the webpage specifying changes in the new update.
* CurrentVersion (Version): The newest version of the application is available to download.
* InstalledVersion (Version): Version of the application currently installed on the user's PC.
* Mandatory (Mandatory): Shows if the update is required or optional.

## Handling parsing logic manually

If you want to use another format instead of XML as an AppCast file, then you need to handle the parsing logic by
subscribing to ParseUpdateInfoEvent. You can do it as follows.

````csharp
AutoUpdater.ParseUpdateInfoEvent += AutoUpdaterOnParseUpdateInfoEvent;
AutoUpdater.Start("https://rbsoft.org/updates/AutoUpdaterTest.json");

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

You can follow the below steps to build the project on your local development environment.

* Disable signing from project properties of both AutoUpdater.NET and ZipExtractor.
* Edit both .csproj files of AutoUpdater.NET and ZipExtractor and change the following line. Use the .NET version you
  prefer.

  Before

  ```xml
  <TargetFrameworks>net472;netcoreapp3.1;net5.0-windows</TargetFrameworks>
  ```

  After

  ```xml
  <TargetFramework>net5.0-windows</TargetFramework>
  ```

* Build ZipExtractor project in "Release" configuration to create the executable in the Resources folder. While
  compiling it for .NET Core 3.1 or above, you have to use publish command instead of build as
  shown [here](https://learn.microsoft.com/en-us/dotnet/core/tutorials/publishing-with-visual-studio?pivots=dotnet-7-0)
  and copy the resulting executable to the "AutoUpdater.NET/Resources" folder.
