using System;
using System.IO;
using FluentFTP;
using Xunit;

namespace AutoUpdaterDotNET.IntegrationTests.Helpers;

/// <summary>
///     Serves files over one kind of URL, so a theory can run once for every source AutoUpdater.NET downloads from.
///     HTTPS, FTPS and FTPES use TestCertificate, so tests set ServerCertificateValidationCallback to
///     TestCertificate.Trust.
/// </summary>
internal sealed class UpdateSource : IDisposable
{
    private readonly TempFolder _folder;
    private readonly FakeFtpServer _ftpServer;
    private readonly FakeHttpServer _httpServer;
    private readonly string _kind;

    public UpdateSource(string kind)
    {
        _kind = kind;
        switch (kind)
        {
            case "http":
            case "https":
                // Each source has its own authentication object, which the server requires. Downloader creates a new
                // HttpClient for each such object, and only then reads the certificate callback that the test set.
                _httpServer = new FakeHttpServer(kind == "https" ? TestCertificate.Instance : null);
                Authentication = new BasicAuthentication("user", "password");
                _httpServer.RequiredAuthorization = Authentication.ToString();
                break;
            case "ftp":
                _ftpServer = new FakeFtpServer();
                break;
            case "ftps":
                _ftpServer = new FakeFtpServer(FtpEncryptionMode.Implicit);
                break;
            case "ftpes":
                _ftpServer = new FakeFtpServer(FtpEncryptionMode.Explicit);
                break;
            case "share":
                Assert.SkipUnless(Directory.Exists(GetSharePath(Path.GetTempPath())),
                    @"The temp folder can't be reached through the administrative share \\localhost\<drive>$.");
                break;
        }

        // Dispose doesn't run when the constructor throws, so the folder is only created after the share check.
        _folder = new TempFolder();
    }

    public static TheoryData<string> Kinds => ["http", "https", "ftp", "ftps", "ftpes", "file", "share"];

    /// <summary>
    ///     The authentication to download with, or null when the source needs none.
    /// </summary>
    public IAuthentication Authentication { get; }

    public void Dispose()
    {
        _httpServer?.Dispose();
        _ftpServer?.Dispose();
        _folder.Dispose();
    }

    /// <summary>
    ///     Makes the content available under the name, and returns its URL.
    /// </summary>
    public string Publish(string name, byte[] content)
    {
        switch (_kind)
        {
            case "http":
            case "https":
                _httpServer.Responses[$"/{name}"] = FakeHttpServer.Ok(content);
                return _httpServer.GetUrl($"/{name}");
            case "ftp":
            case "ftps":
            case "ftpes":
                _ftpServer.Files[$"{FakeFtpServer.HomeFolder}/{name}"] = content;
                return _ftpServer.GetUrl(name, $"{_ftpServer.UserName}:{_ftpServer.Password}");
            case "file":
                return new Uri(_folder.CreateFile(name, content)).AbsoluteUri;
            default:
                return GetSharePath(_folder.CreateFile(name, content));
        }
    }

    // Windows shares every drive as \\localhost\C$ and so on.
    private static string GetSharePath(string path)
    {
        return $@"\\localhost\{path[0]}${path.Substring(2)}";
    }
}