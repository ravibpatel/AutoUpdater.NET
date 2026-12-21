using System;
using System.Net;
using Xunit;

namespace AutoUpdaterDotNET.Tests;

public class UpdateFileNameTests
{
    private const string UrlFileName = "setup.exe";
    private const string HeaderFileName = "update.msi";
    private const string ContentDispositionHeader = $"attachment; filename=\"{HeaderFileName}\"";

    private static readonly Uri DownloadUri = new($"https://example.com/downloads/{UrlFileName}");

    [Theory]
    [InlineData("https://example.com/downloads/setup.exe", "setup.exe")]
    [InlineData("https://example.com/download.php?id=1", "download.php")]
    [InlineData("https://example.com/My%20App.zip", "My App.zip")]
    [InlineData(@"\\server\share\update.zip", "update.zip")]
    public void GetFileName_NoContentDisposition_UsesUrl(string url, string expected)
    {
        string fileName = DownloadUpdateDialog.GetFileName(null, new Uri(url));

        Assert.Equal(expected, fileName);
    }

    [Fact]
    public void GetFileName_ContentDisposition_WinsOverUrl()
    {
        string fileName = DownloadUpdateDialog.GetFileName(ContentDispositionHeader, DownloadUri);

        Assert.Equal(HeaderFileName, fileName);
    }

    [Theory]
    [InlineData("attachment; filename")]
    [InlineData("attachment; filename=\"a.zip\"; filename=\"b.zip\"")]
    public void GetFileName_MalformedContentDisposition_UsesUrl(string contentDisposition)
    {
        string fileName = DownloadUpdateDialog.GetFileName(contentDisposition, DownloadUri);

        Assert.Equal(UrlFileName, fileName);
    }

    [Theory]
    [InlineData("attachment; filename=\"../../evil.exe\"")]
    [InlineData("attachment; filename=\"C:/Windows/evil.exe\"")]
    public void GetFileName_PathInContentDisposition_KeepsOnlyFileName(string contentDisposition)
    {
        string fileName = DownloadUpdateDialog.GetFileName(contentDisposition, DownloadUri);

        Assert.Equal("evil.exe", fileName);
    }

    [Theory]
    [InlineData("attachment; filename=\"..\"")]
    [InlineData("attachment; filename=\"...\"")]
    [InlineData("attachment; filename=\" \"")]
    [InlineData("attachment; filename=\"a|b.exe\"")]
    [InlineData("attachment; filename=\"a*b.exe\"")]
    public void GetFileName_UnusableName_ThrowsWebException(string contentDisposition)
    {
        void GetFileName()
        {
            DownloadUpdateDialog.GetFileName(contentDisposition, DownloadUri);
        }

        Assert.Throws<WebException>(GetFileName);
    }

    [Fact]
    public void GetFileName_UrlEndsWithSlash_ThrowsWebException()
    {
        var uri = new Uri("https://example.com/downloads/");

        void GetFileName()
        {
            DownloadUpdateDialog.GetFileName(null, uri);
        }

        Assert.Throws<WebException>(GetFileName);
    }
}