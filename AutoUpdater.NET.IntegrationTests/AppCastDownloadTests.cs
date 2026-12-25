using System;
using System.Security.Cryptography;
using System.Text;
using AutoUpdaterDotNET.IntegrationTests.Helpers;
using AutoUpdaterDotNET.Properties;
using AutoUpdaterDotNET.Tests;
using Xunit;

namespace AutoUpdaterDotNET.IntegrationTests;

public class AppCastDownloadTests
{
    private const string Target = "/update.xml";
    private const string Checksum = "2937013f2181810606b2a799b05bda2849f3e369a20982a4138f0e0a55984ce4";
    private const string Arguments = "/lang=é";
    private const string EntityVersion = "9.0.0.0";

    private const string AppCast =
        $"<item><version>2.0.0.0</version><url>https://example.com/update.zip</url><args>{Arguments}</args>" +
        $"<checksum>{Checksum}</checksum></item>\n";

    private const string AppCastWithoutChecksum =
        "<item><version>2.0.0.0</version><url>https://example.com/update.zip</url></item>\n";

    private static FakeHttpServer CreateServer(byte[] response)
    {
        var server = new FakeHttpServer();
        server.Responses[Target] = response;
        return server;
    }

    private static AutoUpdaterSettings CreateSettings()
    {
        var settings = new AutoUpdaterSettings();
        settings.Builder.WithInstalledVersion(new Version(1, 0, 0, 0));
        return settings;
    }

    [Fact]
    public void Start_BrokenXml_ReportsInvalidOperationException()
    {
        using AutoUpdaterSettings settings = CreateSettings();
        using FakeHttpServer server = CreateServer(FakeHttpServer.Ok("<item><version>2.0.0.0</item>"));

        UpdateInfoEventArgs report = settings.Check(server.GetUrl(Target));

        Assert.IsType<InvalidOperationException>(report.Error);
    }

    [Fact]
    public void Start_ExternalEntity_DoesNotReadIt()
    {
        using AutoUpdaterSettings settings = CreateSettings();
        using var folder = new TempFolder();
        string entityUrl = new Uri(folder.CreateFile("version.txt", Encoding.ASCII.GetBytes(EntityVersion)))
            .AbsoluteUri;
        using FakeHttpServer server = CreateServer(FakeHttpServer.Ok(
            $"<!DOCTYPE item [<!ENTITY version SYSTEM \"{entityUrl}\">]>" +
            "<item><version>&version;</version><url>https://example.com/update.zip</url></item>"));

        UpdateInfoEventArgs report = settings.Check(server.GetUrl(Target));

        Assert.NotEqual(EntityVersion, report.CurrentVersion);
    }

    [Theory]
    [InlineData("utf-16")]
    [InlineData("iso-8859-1")]
    public void Start_CharsetWithoutByteOrderMark_ReadsTextInIt(string charset)
    {
        using AutoUpdaterSettings settings = CreateSettings();
        byte[] body = Encoding.GetEncoding(charset).GetBytes(AppCast);
        using FakeHttpServer server =
            CreateServer(FakeHttpServer.Ok(body, $"Content-Type: text/xml; charset={charset}"));

        UpdateInfoEventArgs report = settings.Check(server.GetUrl(Target));

        Assert.Equal(Arguments, report.InstallerArgs);
    }

    [Theory]
    [InlineData("utf-8")]
    [InlineData("iso-8859-1")]
    public void Start_DeclaredEncodingWithoutCharset_ReadsTextInIt(string encoding)
    {
        using AutoUpdaterSettings settings = CreateSettings();
        byte[] body = Encoding.GetEncoding(encoding)
            .GetBytes($"<?xml version=\"1.0\" encoding=\"{encoding}\"?>{AppCast}");
        using FakeHttpServer server = CreateServer(FakeHttpServer.Ok(body, "Content-Type: text/xml"));

        UpdateInfoEventArgs report = settings.Check(server.GetUrl(Target));

        Assert.Equal(Arguments, report.InstallerArgs);
    }

    [Fact]
    public void Start_ByteOrderMark_WinsOverCharset()
    {
        using AutoUpdaterSettings settings = CreateSettings();
        byte[] body = [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(AppCast)];
        using FakeHttpServer server =
            CreateServer(FakeHttpServer.Ok(body, "Content-Type: text/xml; charset=iso-8859-1"));

        UpdateInfoEventArgs report = settings.Check(server.GetUrl(Target));

        Assert.Equal(Arguments, report.InstallerArgs);
    }

    [Fact]
    public void Start_SignedAppCast_ReportsUpdate()
    {
        using AutoUpdaterSettings settings = CreateSettings();
        using var key = new TestKey();
        using FakeHttpServer server = CreateServer(FakeHttpServer.Ok(key.Sign(AppCast)));
        settings.Builder.WithPublicKey(key.PublicKey);

        UpdateInfoEventArgs report = settings.Check(server.GetUrl(Target));

        Assert.Null(report.Error);
        Assert.True(report.IsUpdateAvailable);
    }

    [Fact]
    public void Start_SignedAppCastWithOtherCharset_ReadsItAsUtf8()
    {
        using AutoUpdaterSettings settings = CreateSettings();
        using var key = new TestKey();
        using FakeHttpServer server = CreateServer(FakeHttpServer.Ok(key.Sign(AppCast),
            "Content-Type: text/xml; charset=iso-8859-1"));
        settings.Builder.WithPublicKey(key.PublicKey);

        UpdateInfoEventArgs report = settings.Check(server.GetUrl(Target));

        Assert.Equal(Arguments, report.InstallerArgs);
    }

    [Fact]
    public void Start_UnsignedAppCastWithPublicKey_ReportsInvalidSignature()
    {
        using AutoUpdaterSettings settings = CreateSettings();
        using var key = new TestKey();
        using FakeHttpServer server = CreateServer(FakeHttpServer.Ok(AppCast));
        settings.Builder.WithPublicKey(key.PublicKey);

        UpdateInfoEventArgs report = settings.Check(server.GetUrl(Target));

        Assert.IsType<CryptographicException>(report.Error);
        Assert.Equal(Resources.AppCastSignatureInvalidMessage, report.Error.Message);
    }

    [Fact]
    public void Start_ChangedSignedAppCast_ReportsInvalidSignature()
    {
        using AutoUpdaterSettings settings = CreateSettings();
        using var key = new TestKey();
        byte[] body = key.Sign(AppCast);
        body[AppCast.IndexOf('2')] = (byte) '9';
        using FakeHttpServer server = CreateServer(FakeHttpServer.Ok(body));
        settings.Builder.WithPublicKey(key.PublicKey);

        UpdateInfoEventArgs report = settings.Check(server.GetUrl(Target));

        Assert.IsType<CryptographicException>(report.Error);
        Assert.Equal(Resources.AppCastSignatureInvalidMessage, report.Error.Message);
    }

    [Fact]
    public void Start_SignedAppCastWithoutChecksum_ReportsChecksumRequired()
    {
        using AutoUpdaterSettings settings = CreateSettings();
        using var key = new TestKey();
        using FakeHttpServer server = CreateServer(FakeHttpServer.Ok(key.Sign(AppCastWithoutChecksum)));
        settings.Builder.WithPublicKey(key.PublicKey);

        UpdateInfoEventArgs report = settings.Check(server.GetUrl(Target));

        Assert.IsType<CryptographicException>(report.Error);
        Assert.Equal(Resources.ChecksumRequiredMessage, report.Error.Message);
    }

    [Fact]
    public void Start_SignedAppCastWithoutChecksumOpeningDownloadPage_ReportsUpdate()
    {
        using AutoUpdaterSettings settings = CreateSettings();
        using var key = new TestKey();
        using FakeHttpServer server = CreateServer(FakeHttpServer.Ok(key.Sign(AppCastWithoutChecksum)));
        settings.Builder.WithPublicKey(key.PublicKey).WithManualDownload();

        UpdateInfoEventArgs report = settings.Check(server.GetUrl(Target));

        Assert.Null(report.Error);
        Assert.True(report.IsUpdateAvailable);
    }

    [Fact]
    public void Start_SignedForcedDownloadWithoutChecksumOpeningDownloadPage_ReportsChecksumRequired()
    {
        using AutoUpdaterSettings settings = CreateSettings();
        using var key = new TestKey();
        using FakeHttpServer server = CreateServer(FakeHttpServer.Ok(key.Sign(
            "<item><version>2.0.0.0</version><url>https://example.com/update.zip</url>" +
            "<mandatory mode=\"2\">true</mandatory></item>\n")));
        settings.Builder.WithPublicKey(key.PublicKey).WithManualDownload();

        UpdateInfoEventArgs report = settings.Check(server.GetUrl(Target));

        Assert.IsType<CryptographicException>(report.Error);
        Assert.Equal(Resources.ChecksumRequiredMessage, report.Error.Message);
    }

    [Fact]
    public void Start_ReminderComesDue_ChecksAgainAndReportsUpdate()
    {
        using AutoUpdaterSettings settings = CreateSettings();
        using FakeHttpServer server = CreateServer(FakeHttpServer.Ok(AppCast));
        settings.Storage.SetRemindLater(DateTime.Now.AddSeconds(3));

        settings.Check(server.GetUrl(Target));
        UpdateInfoEventArgs report = settings.WaitForReport();

        Assert.True(report.IsUpdateAvailable);
        Assert.Equal(2, server.Requests.Count);
    }
}