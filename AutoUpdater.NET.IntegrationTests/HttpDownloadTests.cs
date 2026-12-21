using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AutoUpdaterDotNET.IntegrationTests.Helpers;
using AutoUpdaterDotNET.Properties;
using Xunit;

namespace AutoUpdaterDotNET.IntegrationTests;

public class HttpDownloadTests
{
    private const string Target = "/update.zip";
    private const string Body = "update";

    // Base64 of "user:password".
    private const string BasicAuthorization = "Basic dXNlcjpwYXNzd29yZA==";

    // Promises 100 bytes but sends 5, then closes the connection.
    private const string CutOffResponse = "HTTP/1.1 200 OK\r\nContent-Length: 100\r\n\r\nshort";

    private static FakeHttpServer CreateServer(params string[] headers)
    {
        var server = new FakeHttpServer();
        server.Responses[Target] = FakeHttpServer.Ok(Body, headers);
        return server;
    }

    [Fact]
    public void DownloadData_Ok_ReturnsBody()
    {
        using FakeHttpServer server = CreateServer();

        byte[] data = new Downloader(new AutoUpdaterBuilder(), null).DownloadData(new Uri(server.GetUrl(Target)));

        Assert.Equal(Body, Encoding.UTF8.GetString(data));
    }

    [Fact]
    public async Task DownloadFileAsync_Ok_WritesBodyAndReportsProgressUpToLength()
    {
        using FakeHttpServer server = CreateServer();
        using var folder = new TempFolder();
        string path = folder.GetPath("update.zip");
        var progress = new ProgressRecorder();

        await new Downloader(new AutoUpdaterBuilder(), null)
            .DownloadFileAsync(
                new Uri(server.GetUrl(Target)),
                path,
                progress,
                TestContext.Current.CancellationToken
            );

        Assert.Equal(Body, File.ReadAllText(path));
        Assert.Equal((Body.Length, Body.Length), progress.Reports.Last());
    }

    [Fact]
    public void DownloadData_Redirect_SetsResponseUriToNewUrl()
    {
        using FakeHttpServer server = CreateServer();
        server.Responses["/latest"] = FakeHttpServer.Response("302 Found", [], $"Location: {Target}");
        var downloader = new Downloader(new AutoUpdaterBuilder(), null);

        downloader.DownloadData(new Uri(server.GetUrl("/latest")));

        Assert.Equal(server.GetUrl(Target), downloader.ResponseUri.AbsoluteUri);
    }

    [Theory]
    [InlineData("utf-16", "utf-16")]
    [InlineData("\"iso-8859-1\"", "iso-8859-1")]
    public void DownloadData_Charset_SetsEncoding(string charset, string expected)
    {
        using FakeHttpServer server = CreateServer($"Content-Type: text/xml; charset={charset}");
        var downloader = new Downloader(new AutoUpdaterBuilder(), null);

        downloader.DownloadData(new Uri(server.GetUrl(Target)));

        Assert.Equal(expected, downloader.Encoding.WebName);
    }

    [Fact]
    public void DownloadData_UnknownCharset_LeavesEncodingNull()
    {
        using FakeHttpServer server = CreateServer("Content-Type: text/xml; charset=x-unknown");
        var downloader = new Downloader(new AutoUpdaterBuilder(), null);

        downloader.DownloadData(new Uri(server.GetUrl(Target)));

        Assert.Null(downloader.Encoding);
    }

    [Fact]
    public void DownloadData_ContentDisposition_SetsIt()
    {
        const string contentDisposition = "attachment; filename=\"setup.exe\"";
        using FakeHttpServer server = CreateServer($"Content-Disposition: {contentDisposition}");
        var downloader = new Downloader(new AutoUpdaterBuilder(), null);

        downloader.DownloadData(new Uri(server.GetUrl(Target)));

        Assert.Equal(contentDisposition, downloader.ContentDisposition);
    }

    [Fact]
    public void DownloadData_HttpUserAgent_SendsIt()
    {
        const string userAgent = "AutoUpdater.NET tests";
        using FakeHttpServer server = CreateServer();
        AutoUpdaterBuilder settings = new AutoUpdaterBuilder().WithUserAgent(userAgent);

        new Downloader(settings, null).DownloadData(new Uri(server.GetUrl(Target)));

        Assert.Equal(userAgent, server.Requests.Single().Headers["User-Agent"]);
    }

    [Fact]
    public void DownloadData_Request_AsksProxiesNotToCache()
    {
        using FakeHttpServer server = CreateServer();

        new Downloader(new AutoUpdaterBuilder(), null).DownloadData(new Uri(server.GetUrl(Target)));

        ReceivedRequest request = server.Requests.Single();
        Assert.Equal("no-cache", request.Headers["Pragma"]);
        Assert.Contains("no-cache", request.Headers["Cache-Control"]);
        Assert.Contains("no-store", request.Headers["Cache-Control"]);
    }

    [Fact]
    public void DownloadData_BasicAuthentication_SendsCredentials()
    {
        using FakeHttpServer server = CreateServer();
        server.RequiredAuthorization = BasicAuthorization;

        byte[] data = new Downloader(new AutoUpdaterBuilder(), new BasicAuthentication("user", "password"))
            .DownloadData(new Uri(server.GetUrl(Target)));

        Assert.Equal(Body, Encoding.UTF8.GetString(data));
    }

    [Fact]
    public void DownloadData_NetworkAuthentication_AnswersChallenge()
    {
        using FakeHttpServer server = CreateServer();
        server.RequiredAuthorization = BasicAuthorization;

        byte[] data = new Downloader(new AutoUpdaterBuilder(), new NetworkAuthentication("user", "password"))
            .DownloadData(new Uri(server.GetUrl(Target)));

        Assert.Equal(Body, Encoding.UTF8.GetString(data));
    }

    [Fact]
    public void DownloadData_CustomAuthentication_SendsHeaderAsGiven()
    {
        const string authorization = "Token abc";
        using FakeHttpServer server = CreateServer();
        server.RequiredAuthorization = authorization;

        byte[] data = new Downloader(new AutoUpdaterBuilder(), new CustomAuthentication(authorization))
            .DownloadData(new Uri(server.GetUrl(Target)));

        Assert.Equal(Body, Encoding.UTF8.GetString(data));
    }

    [Fact]
    public void DownloadData_WrongPassword_ThrowsProtocolError()
    {
        using FakeHttpServer server = CreateServer();
        server.RequiredAuthorization = BasicAuthorization;
        var downloader = new Downloader(new AutoUpdaterBuilder(), new BasicAuthentication("user", "wrong"));
        var uri = new Uri(server.GetUrl(Target));

        void Download()
        {
            downloader.DownloadData(uri);
        }

        var exception = Assert.Throws<WebException>(Download);
        Assert.Equal(WebExceptionStatus.ProtocolError, exception.Status);
    }

    [Theory]
    [InlineData("404 Not Found", 404, "Not Found")]
    [InlineData("500 Internal Server Error", 500, "Internal Server Error")]
    public void DownloadData_HttpError_ThrowsProtocolErrorWithStatus(string status, int statusCode, string reasonPhrase)
    {
        using var server = new FakeHttpServer();
        server.Responses[Target] = FakeHttpServer.Response(status, []);
        var downloader = new Downloader(new AutoUpdaterBuilder(), null);
        var uri = new Uri(server.GetUrl(Target));

        void Download()
        {
            downloader.DownloadData(uri);
        }

        var exception = Assert.Throws<WebException>(Download);
        Assert.Equal(WebExceptionStatus.ProtocolError, exception.Status);
        Assert.Equal(string.Format(Resources.ServerErrorMessage, statusCode, reasonPhrase), exception.Message);
    }

    [Fact]
    public void DownloadData_ConnectionRefused_ThrowsWebException()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var uri = new Uri($"http://127.0.0.1:{((IPEndPoint) listener.LocalEndpoint).Port}{Target}");
        listener.Stop();

        void Download()
        {
            new Downloader(new AutoUpdaterBuilder(), null).DownloadData(uri);
        }

        Assert.Throws<WebException>(Download);
    }

    [Fact]
    public void DownloadData_UnknownHost_ThrowsNameResolutionFailure()
    {
        var uri = new Uri("http://autoupdater-tests.invalid/update.zip");

        void Download()
        {
            new Downloader(new AutoUpdaterBuilder(), null).DownloadData(uri);
        }

        var exception = Assert.Throws<WebException>(Download);
        Assert.Equal(WebExceptionStatus.NameResolutionFailure, exception.Status);
    }

    [Fact]
    public void DownloadData_ResponseCutOff_ThrowsWebException()
    {
        using var server = new FakeHttpServer();
        server.Responses[Target] = Encoding.ASCII.GetBytes(CutOffResponse);
        var uri = new Uri(server.GetUrl(Target));

        void Download()
        {
            new Downloader(new AutoUpdaterBuilder(), null).DownloadData(uri);
        }

        Assert.Throws<WebException>(Download);
    }

    [Fact]
    public async Task DownloadFileAsync_ResponseCutOff_ThrowsWebException()
    {
        using var server = new FakeHttpServer();
        using var folder = new TempFolder();
        server.Responses[Target] = Encoding.ASCII.GetBytes(CutOffResponse);
        var uri = new Uri(server.GetUrl(Target));
        string path = folder.GetPath("update.zip");

        Task Download()
        {
            return new Downloader(new AutoUpdaterBuilder(), null).DownloadFileAsync(uri, path, null,
                TestContext.Current.CancellationToken);
        }

        await Assert.ThrowsAsync<WebException>(Download);
    }

    [Fact]
    public async Task DownloadFileAsync_Cancelled_ThrowsOperationCanceledException()
    {
        using FakeHttpServer server = CreateServer();
        using var folder = new TempFolder();
        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        server.HoldsConnections = true;
        var uri = new Uri(server.GetUrl(Target));
        string path = folder.GetPath("update.zip");
        CancellationToken token = cancellation.Token;

        Task Download()
        {
            return new Downloader(new AutoUpdaterBuilder(), null).DownloadFileAsync(uri, path, null, token);
        }

        await Assert.ThrowsAnyAsync<OperationCanceledException>(Download);
    }

    [Fact]
    public void DownloadData_CertificateCallbackAccepts_ReturnsBody()
    {
        using var server = new FakeHttpServer(TestCertificate.Instance);
        server.Responses[Target] = FakeHttpServer.Ok(Body);
        AutoUpdaterBuilder settings = new AutoUpdaterBuilder().OnCertificateValidation(TestCertificate.Trust);

        byte[] data = new Downloader(settings, null).DownloadData(new Uri(server.GetUrl(Target)));

        Assert.Equal(Body, Encoding.UTF8.GetString(data));
    }

    [Fact]
    public void DownloadData_CertificateCallbackRejects_ThrowsWebException()
    {
        using var server = new FakeHttpServer(TestCertificate.Instance);
        server.Responses[Target] = FakeHttpServer.Ok(Body);
        AutoUpdaterBuilder settings = new AutoUpdaterBuilder().OnCertificateValidation(TestCertificate.Reject);
        var downloader = new Downloader(settings, null);
        var uri = new Uri(server.GetUrl(Target));

        void Download()
        {
            downloader.DownloadData(uri);
        }

        Assert.Throws<WebException>(Download);
    }

    [Fact]
    public void DownloadData_UntrustedCertificateWithoutCallback_ThrowsWebException()
    {
        using var server = new FakeHttpServer(TestCertificate.Instance);
        server.Responses[Target] = FakeHttpServer.Ok(Body);
        var downloader = new Downloader(new AutoUpdaterBuilder(), null);
        var uri = new Uri(server.GetUrl(Target));

        void Download()
        {
            downloader.DownloadData(uri);
        }

        Assert.Throws<WebException>(Download);
    }

    [Fact]
    public void DownloadData_Proxy_SendsRequestThroughIt()
    {
        const string url = "http://update.example/update.zip";
        using var proxy = new FakeHttpServer();
        proxy.Responses[url] = FakeHttpServer.Ok(Body);
        AutoUpdaterBuilder settings = new AutoUpdaterBuilder().WithProxy(new WebProxy(proxy.GetUrl("/")));

        byte[] data = new Downloader(settings, null).DownloadData(new Uri(url));

        Assert.Equal(Body, Encoding.UTF8.GetString(data));
    }
}