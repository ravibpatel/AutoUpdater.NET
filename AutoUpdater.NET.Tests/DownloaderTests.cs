using System;
using System.Net;
using Xunit;

namespace AutoUpdaterDotNET.Tests;

public class DownloaderTests
{
    [Fact]
    public void DownloadData_UnsupportedScheme_ThrowsWebException()
    {
        var downloader = new Downloader(new AutoUpdaterBuilder(), null);

        void Download()
        {
            downloader.DownloadData(new Uri("gopher://example.com/AppCast.xml"));
        }

        var exception = Assert.Throws<WebException>(Download);
        Assert.IsType<NotSupportedException>(exception.InnerException);
    }
}