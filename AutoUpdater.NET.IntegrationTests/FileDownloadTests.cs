using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using AutoUpdaterDotNET.IntegrationTests.Helpers;
using Xunit;

namespace AutoUpdaterDotNET.IntegrationTests;

public class FileDownloadTests
{
    private const string FileName = "update.zip";
    private static readonly byte[] Content = Encoding.ASCII.GetBytes("update");

    [Fact]
    public void DownloadData_LocalPath_ReturnsFile()
    {
        using var folder = new TempFolder();
        string path = folder.CreateFile(FileName, Content);

        byte[] data = new Downloader(new AutoUpdaterBuilder(), null).DownloadData(new Uri(path));

        Assert.Equal(Content, data);
    }

    [Fact]
    public void DownloadData_FileUrl_ReturnsFile()
    {
        using var folder = new TempFolder();
        string url = new Uri(folder.CreateFile(FileName, Content)).AbsoluteUri;

        byte[] data = new Downloader(new AutoUpdaterBuilder(), null).DownloadData(new Uri(url));

        Assert.Equal(Content, data);
    }

    [Fact]
    public async Task DownloadFileAsync_LocalPath_ReportsProgressUpToLength()
    {
        using var folder = new TempFolder();
        string source = folder.CreateFile(FileName, Content);
        var progress = new ProgressRecorder();

        await new Downloader(new AutoUpdaterBuilder(), null)
            .DownloadFileAsync(
                new Uri(source),
                folder.GetPath("copy.zip"),
                progress,
                TestContext.Current.CancellationToken
            );

        Assert.Equal((Content.Length, Content.Length), progress.Reports.Last());
    }

    [Fact]
    public void DownloadData_MissingFile_ThrowsWebExceptionForFileNotFound()
    {
        using var folder = new TempFolder();
        var uri = new Uri(folder.GetPath(FileName));

        void Download()
        {
            new Downloader(new AutoUpdaterBuilder(), null).DownloadData(uri);
        }

        var exception = Assert.Throws<WebException>(Download);
        Assert.IsType<FileNotFoundException>(exception.InnerException);
    }

    [Fact]
    public void DownloadData_FileOpenForWriting_ThrowsWebExceptionForIOException()
    {
        using var folder = new TempFolder();
        string path = folder.CreateFile(FileName, Content);
        using var lockedFile = new FileStream(path, FileMode.Open, FileAccess.Write, FileShare.None);

        void Download()
        {
            new Downloader(new AutoUpdaterBuilder(), null).DownloadData(new Uri(path));
        }

        var exception = Assert.Throws<WebException>(Download);
        Assert.IsType<IOException>(exception.InnerException);
    }
}