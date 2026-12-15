using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using AutoUpdaterDotNET.IntegrationTests.Helpers;
using AutoUpdaterDotNET.Tests;
using Xunit;

namespace AutoUpdaterDotNET.IntegrationTests;

public class AllSourcesTests
{
    private const string AppCastName = "update.xml";
    private const string UpdateFileName = "update.zip";

    private const string AppCast =
        "<item><version>2.0.0.0</version><url>https://example.com/update.zip</url></item>";

    private static readonly byte[] UpdateFile = Encoding.ASCII.GetBytes("update");

    [Theory]
    [MemberData(nameof(UpdateSource.Kinds), MemberType = typeof(UpdateSource))]
    public void Start_AppCastFromSource_ReportsUpdate(string kind)
    {
        using var settings = new AutoUpdaterSettings();
        using var source = new UpdateSource(kind);
        string appCastUrl = source.Publish(AppCastName, Encoding.UTF8.GetBytes(AppCast));
        AutoUpdater.BasicAuthXML = source.Authentication;
        AutoUpdater.ServerCertificateValidationCallback = TestCertificate.Trust;
        AutoUpdater.InstalledVersion = new Version(1, 0, 0, 0);

        UpdateInfoEventArgs report = settings.Check(appCastUrl);

        Assert.Null(report.Error);
        Assert.True(report.IsUpdateAvailable);
    }

    [Theory]
    [MemberData(nameof(UpdateSource.Kinds), MemberType = typeof(UpdateSource))]
    public async Task DownloadFileAsync_UpdateFromSource_WritesFile(string kind)
    {
        using var settings = new AutoUpdaterSettings();
        using var source = new UpdateSource(kind);
        using var folder = new TempFolder();
        string url = source.Publish(UpdateFileName, UpdateFile);
        string path = folder.GetPath(UpdateFileName);
        AutoUpdater.ServerCertificateValidationCallback = TestCertificate.Trust;
        var downloader = new Downloader(source.Authentication);

        await downloader.DownloadFileAsync(new Uri(url), path, null, TestContext.Current.CancellationToken);

        Assert.Equal(UpdateFile, File.ReadAllBytes(path));
    }
}