using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using AutoUpdaterDotNET.IntegrationTests.Helpers;
using FluentFTP;
using Xunit;

namespace AutoUpdaterDotNET.IntegrationTests;

public class FtpDownloadTests
{
    private const string FileName = "update.zip";
    private const string Content = "update";

    private static FakeFtpServer CreateServer(FtpEncryptionMode encryptionMode = FtpEncryptionMode.None)
    {
        var server = new FakeFtpServer(encryptionMode);
        server.Files[$"{FakeFtpServer.HomeFolder}/{FileName}"] = Encoding.UTF8.GetBytes(Content);
        return server;
    }

    private static byte[] Download(string url)
    {
        return Download(new AutoUpdaterBuilder(), url);
    }

    private static byte[] Download(AutoUpdaterBuilder settings, string url)
    {
        return new Downloader(settings, null).DownloadData(new Uri(url));
    }

    [Fact]
    public void DownloadData_FtpCredentials_LogsInWithThem()
    {
        using FakeFtpServer server = CreateServer();
        AutoUpdaterBuilder settings =
            new AutoUpdaterBuilder().WithFtpCredentials(new NetworkCredential(server.UserName, server.Password));

        byte[] data = Download(settings, server.GetUrl(FileName));

        Assert.Equal(Content, Encoding.UTF8.GetString(data));
    }

    [Fact]
    public void DownloadData_CredentialsInUrl_LogsInWithThem()
    {
        using FakeFtpServer server = CreateServer();

        byte[] data = Download(server.GetUrl(FileName, $"{server.UserName}:{server.Password}"));

        Assert.Equal(Content, Encoding.UTF8.GetString(data));
    }

    [Fact]
    public void DownloadData_EscapedCredentialsInUrl_LogsInWithUnescapedOnes()
    {
        using FakeFtpServer server = CreateServer();
        server.UserName = "user@example.com";
        server.Password = "pass:word";

        byte[] data = Download(server.GetUrl(FileName, "user%40example.com:pass%3Aword"));

        Assert.Equal(Content, Encoding.UTF8.GetString(data));
    }

    [Fact]
    public void DownloadData_FtpCredentialsWithDomain_LogsInAsDomainBackslashUser()
    {
        using FakeFtpServer server = CreateServer();
        server.UserName = @"domain\user";
        AutoUpdaterBuilder settings =
            new AutoUpdaterBuilder().WithFtpCredentials(new NetworkCredential("user", server.Password, "domain"));

        byte[] data = Download(settings, server.GetUrl(FileName));

        Assert.Equal(Content, Encoding.UTF8.GetString(data));
    }

    [Fact]
    public void DownloadData_NoCredentials_LogsInAnonymously()
    {
        using FakeFtpServer server = CreateServer();

        Download(server.GetUrl(FileName));

        Assert.Contains("USER anonymous", server.Commands);
    }

    [Fact]
    public void DownloadData_WrongPassword_ThrowsWebException()
    {
        using FakeFtpServer server = CreateServer();
        string url = server.GetUrl(FileName, $"{server.UserName}:wrong");

        void DownloadUrl()
        {
            Download(url);
        }

        Assert.Throws<WebException>(DownloadUrl);
    }

    [Fact]
    public void DownloadData_MissingFile_ThrowsWebException()
    {
        using FakeFtpServer server = CreateServer();
        string url = server.GetUrl("missing.zip");

        void DownloadUrl()
        {
            Download(url);
        }

        Assert.Throws<WebException>(DownloadUrl);
    }

    [Fact]
    public void DownloadData_RelativePath_ReadsFromLoginFolder()
    {
        using var server = new FakeFtpServer();
        server.Files[$"{FakeFtpServer.HomeFolder}/updates/update.zip"] = Encoding.UTF8.GetBytes(Content);

        byte[] data = Download(server.GetUrl("updates/update.zip"));

        Assert.Equal(Content, Encoding.UTF8.GetString(data));
    }

    [Fact]
    public void DownloadData_PathStartingWithEscapedSlash_ReadsAbsolutePath()
    {
        using var server = new FakeFtpServer();
        server.Files["/updates/update.zip"] = Encoding.UTF8.GetBytes(Content);

        byte[] data = Download(server.GetUrl("%2fupdates/update.zip"));

        Assert.Equal(Content, Encoding.UTF8.GetString(data));
    }

    [Fact]
    public void DownloadData_SpaceInPath_ReadsFile()
    {
        using var server = new FakeFtpServer();
        server.Files[$"{FakeFtpServer.HomeFolder}/My Update.zip"] = Encoding.UTF8.GetBytes(Content);

        byte[] data = Download(server.GetUrl("My%20Update.zip"));

        Assert.Equal(Content, Encoding.UTF8.GetString(data));
    }

    [Fact]
    public async Task DownloadFileAsync_KnownSize_ReportsProgressUpToSize()
    {
        using FakeFtpServer server = CreateServer();
        using var folder = new TempFolder();
        var progress = new ProgressRecorder();

        await new Downloader(new AutoUpdaterBuilder(), null)
            .DownloadFileAsync(
                new Uri(server.GetUrl(FileName)),
                folder.GetPath(FileName),
                progress,
                TestContext.Current.CancellationToken
            );

        Assert.Equal((Content.Length, Content.Length), progress.Reports.Last());
    }

    [Fact]
    public async Task DownloadFileAsync_UnknownSize_WritesFileAndReportsUnknownTotal()
    {
        using FakeFtpServer server = CreateServer();
        using var folder = new TempFolder();
        string path = folder.GetPath(FileName);
        var progress = new ProgressRecorder();
        server.HidesSize = true;

        await new Downloader(new AutoUpdaterBuilder(), null)
            .DownloadFileAsync(
                new Uri(server.GetUrl(FileName)),
                path,
                progress,
                TestContext.Current.CancellationToken
            );

        Assert.Equal(Content, File.ReadAllText(path));
        Assert.Equal((Content.Length, -1L), progress.Reports.Last());
    }

    [Theory]
    [InlineData(FtpEncryptionMode.Implicit)]
    [InlineData(FtpEncryptionMode.Explicit)]
    public void DownloadData_CertificateCallbackRejects_ThrowsWebException(FtpEncryptionMode encryptionMode)
    {
        using FakeFtpServer server = CreateServer(encryptionMode);
        AutoUpdaterBuilder settings = new AutoUpdaterBuilder().OnCertificateValidation(TestCertificate.Reject);
        string url = server.GetUrl(FileName);

        void DownloadUrl()
        {
            Download(settings, url);
        }

        Assert.Throws<WebException>(DownloadUrl);
    }

    [Theory]
    [InlineData(FtpEncryptionMode.Implicit)]
    [InlineData(FtpEncryptionMode.Explicit)]
    public void DownloadData_UntrustedCertificateWithoutCallback_ThrowsWebException(FtpEncryptionMode encryptionMode)
    {
        using FakeFtpServer server = CreateServer(encryptionMode);
        string url = server.GetUrl(FileName);

        void DownloadUrl()
        {
            Download(url);
        }

        Assert.Throws<WebException>(DownloadUrl);
    }

    [Fact]
    public void DownloadData_FtpesServerRefusesTls_NeverSendsPassword()
    {
        using FakeFtpServer server = CreateServer(FtpEncryptionMode.Explicit);
        server.RefusesTls = true;
        string url = server.GetUrl(FileName, $"{server.UserName}:{server.Password}");

        void DownloadUrl()
        {
            Download(url);
        }

        Assert.Throws<WebException>(DownloadUrl);
        Assert.DoesNotContain(server.Commands, command => command.StartsWith("PASS", StringComparison.Ordinal));
    }

    [Fact]
    public void DownloadData_UnknownHost_ThrowsNameResolutionFailure()
    {
        const string url = "ftp://autoupdater-tests.invalid/update.zip";

        void DownloadUrl()
        {
            Download(url);
        }

        var exception = Assert.Throws<WebException>(DownloadUrl);
        Assert.Equal(WebExceptionStatus.NameResolutionFailure, exception.Status);
    }

    [Fact]
    public void DownloadData_ConnectionRefused_ThrowsWebExceptionThatIsNoNameResolutionFailure()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var url = $"ftp://127.0.0.1:{((IPEndPoint) listener.LocalEndpoint).Port}/{FileName}";
        listener.Stop();

        void DownloadUrl()
        {
            Download(url);
        }

        var exception = Assert.Throws<WebException>(DownloadUrl);
        Assert.NotEqual(WebExceptionStatus.NameResolutionFailure, exception.Status);
    }
}