using System;
using System.Globalization;
using System.Threading;
using Xunit;

namespace AutoUpdaterDotNET.Tests;

public class UpdateDialogTests
{
    [Fact]
    public void Constructor_RegionalFormatDiffersFromDisplayLanguage_UsesDisplayLanguage()
    {
        var args = new UpdateInfoEventArgs
        {
            CurrentVersion = "2.0",
            InstalledVersion = new Version(1, 0),
            Settings = AutoUpdater.Create(null).WithAppTitle("MyApp")
        };
        string[] texts = null;

        // The dialog's WebBrowser needs an STA thread. The dialog is only created, never shown.
        var thread = new Thread(() =>
        {
            using var dialog = new UpdateDialog(args);
            texts = [dialog.Text, dialog.Controls["labelUpdate"].Text, dialog.Controls["labelDescription"].Text];
        })
        {
            CurrentCulture = new CultureInfo("de-DE"),
            CurrentUICulture = new CultureInfo("en-US")
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        Assert.Equal(
        [
            "MyApp 2.0 is available!",
            "A new version of MyApp is available!",
            "MyApp 2.0 is now available. You have version 1.0 installed. Would you like to download it now?"
        ], texts);
    }
}