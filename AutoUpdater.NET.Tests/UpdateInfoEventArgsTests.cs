using System;
using System.IO;
using System.Xml.Serialization;
using Xunit;

namespace AutoUpdaterDotNET.Tests;

public class UpdateInfoEventArgsTests
{
    private const string AppCastUrl = "https://example.com/updates/AppCast.xml";

    private static UpdateInfoEventArgs Deserialize(string xml)
    {
        var serializer = new XmlSerializer(typeof(UpdateInfoEventArgs));
        using var reader = new StringReader(xml);
        return (UpdateInfoEventArgs) serializer.Deserialize(reader);
    }

    [Fact]
    public void Deserialize_AppCast_ReadsEveryElement()
    {
        const string xml = """
                           <item>
                             <version>2.0.0.0</version>
                             <url>https://example.com/update.zip</url>
                             <changelog>https://example.com/changes</changelog>
                             <mandatory mode="1" minVersion="1.5.0.0">true</mandatory>
                             <executable>bin\App.exe</executable>
                             <args>/silent</args>
                             <checksum algorithm="SHA512">abc</checksum>
                           </item>
                           """;

        UpdateInfoEventArgs updateInfo = Deserialize(xml);

        Assert.Equal("2.0.0.0", updateInfo.CurrentVersion);
        Assert.Equal("https://example.com/update.zip", updateInfo.DownloadURL);
        Assert.Equal("https://example.com/changes", updateInfo.ChangelogURL);
        Assert.True(updateInfo.Mandatory.Value);
        Assert.Equal(Mode.Forced, updateInfo.Mandatory.UpdateMode);
        Assert.Equal("1.5.0.0", updateInfo.Mandatory.MinimumVersion);
        Assert.Equal(@"bin\App.exe", updateInfo.ExecutablePath);
        Assert.Equal("/silent", updateInfo.InstallerArgs);
        Assert.Equal("abc", updateInfo.CheckSum!.Value);
        Assert.Equal("SHA512", updateInfo.CheckSum.HashingAlgorithm);
    }

    [Fact]
    public void Deserialize_MandatoryLeftOut_IsNotMandatory()
    {
        const string xml = "<item><version>2.0.0.0</version><url>https://example.com/update.zip</url></item>";

        UpdateInfoEventArgs updateInfo = Deserialize(xml);

        Assert.False(updateInfo.Mandatory.Value);
    }

    [Theory]
    [InlineData("update.zip", "https://example.com/updates/update.zip")]
    [InlineData("../update.zip", "https://example.com/update.zip")]
    [InlineData("/downloads/update.zip", "https://example.com/downloads/update.zip")]
    [InlineData("https://cdn.example.com/update.zip", "https://cdn.example.com/update.zip")]
    public void DownloadURL_RelativeOrAbsoluteUrl_ResolvesAgainstAppCastUrl(string url, string expected)
    {
        var settings = new AutoUpdaterBuilder { BaseUri = new Uri(AppCastUrl) };
        var updateInfo = new UpdateInfoEventArgs { DownloadURL = url, Settings = settings };

        string downloadUrl = updateInfo.DownloadURL;

        Assert.Equal(expected, downloadUrl);
    }

    [Theory]
    [InlineData("my app.zip", "https://example.com/updates/my%20app.zip")]
    [InlineData("/data/样例.zip", "https://example.com/data/%E6%A0%B7%E4%BE%8B.zip")]
    [InlineData("get.php?file=my app.zip&v=2", "https://example.com/updates/get.php?file=my%20app.zip&v=2")]
    [InlineData("//cdn.example.com/my app.zip", "https://cdn.example.com/my%20app.zip")]
    public void DownloadURL_RelativeUrlWithUnescapedCharacters_ResolvesToEscapedUrl(string url, string expected)
    {
        var settings = new AutoUpdaterBuilder { BaseUri = new Uri(AppCastUrl) };
        var updateInfo = new UpdateInfoEventArgs { DownloadURL = url, Settings = settings };

        string downloadUrl = updateInfo.DownloadURL;

        Assert.Equal(expected, downloadUrl);
    }

    [Theory]
    [InlineData("my%20app.zip", "https://example.com/updates/my%20app.zip")]
    [InlineData("/data/%E6%A0%B7%E4%BE%8B.zip", "https://example.com/data/%E6%A0%B7%E4%BE%8B.zip")]
    [InlineData("my%20app 2.zip", "https://example.com/updates/my%20app%202.zip")]
    public void DownloadURL_RelativeUrlWithEscapedCharacters_IsNotEscapedAgain(string url, string expected)
    {
        var settings = new AutoUpdaterBuilder { BaseUri = new Uri(AppCastUrl) };
        var updateInfo = new UpdateInfoEventArgs { DownloadURL = url, Settings = settings };

        string downloadUrl = updateInfo.DownloadURL;

        Assert.Equal(expected, downloadUrl);
    }

    [Theory]
    [InlineData("https://cdn.example.com/my app.zip", "https://cdn.example.com/my%20app.zip")]
    [InlineData("ftp://example.com/my app.zip", "ftp://example.com/my%20app.zip")]
    [InlineData("ftps://example.com/my app.zip", "ftps://example.com/my%20app.zip")]
    [InlineData("ftpes://example.com/my app.zip", "ftpes://example.com/my%20app.zip")]
    [InlineData("file:///C:/updates/my%20app.zip", "file:///C:/updates/my%20app.zip")]
    [InlineData(@"\\server\share\my app.zip", "file://server/share/my%20app.zip")]
    [InlineData(@"C:\updates\my app.zip", "file:///C:/updates/my%20app.zip")]
    public void DownloadURL_AbsoluteUrlOrPath_KeepsItsTarget(string url, string expected)
    {
        var settings = new AutoUpdaterBuilder { BaseUri = new Uri(AppCastUrl) };
        var updateInfo = new UpdateInfoEventArgs { DownloadURL = url, Settings = settings };

        string downloadUrl = updateInfo.DownloadURL;

        Assert.Equal(expected, downloadUrl);
    }

    [Fact]
    public void DownloadURL_UrlOnItsOwnLine_IsTrimmed()
    {
        var settings = new AutoUpdaterBuilder { BaseUri = new Uri(AppCastUrl) };
        var updateInfo = new UpdateInfoEventArgs { DownloadURL = "\n    update.zip\n  ", Settings = settings };

        string downloadUrl = updateInfo.DownloadURL;

        Assert.Equal("https://example.com/updates/update.zip", downloadUrl);
    }

    [Fact]
    public void DownloadURL_AppCastOnShare_ResolvesToFileUrl()
    {
        var settings = new AutoUpdaterBuilder { BaseUri = new Uri(@"\\server\share\AppCast.xml") };
        var updateInfo = new UpdateInfoEventArgs { DownloadURL = "update.zip", Settings = settings };

        string downloadUrl = updateInfo.DownloadURL;

        Assert.Equal("file://server/share/update.zip", downloadUrl);
    }

    [Fact]
    public void DownloadURL_RelativeUrlWithoutSettings_ReturnsItUnresolved()
    {
        const string url = "update.zip";
        var updateInfo = new UpdateInfoEventArgs { DownloadURL = url };

        string downloadUrl = updateInfo.DownloadURL;

        Assert.Equal(url, downloadUrl);
    }

    [Fact]
    public void ChangelogURL_RelativeUrl_ResolvesAgainstAppCastUrl()
    {
        var settings = new AutoUpdaterBuilder { BaseUri = new Uri(AppCastUrl) };
        var updateInfo = new UpdateInfoEventArgs { ChangelogURL = "changes.html", Settings = settings };

        string changelogUrl = updateInfo.ChangelogURL;

        Assert.Equal("https://example.com/updates/changes.html", changelogUrl);
    }

    [Fact]
    public void ChangelogURL_RelativeUrlWithUnescapedCharacters_ResolvesToEscapedUrl()
    {
        var settings = new AutoUpdaterBuilder { BaseUri = new Uri(AppCastUrl) };
        var updateInfo = new UpdateInfoEventArgs { ChangelogURL = "change log.html", Settings = settings };

        string changelogUrl = updateInfo.ChangelogURL;

        Assert.Equal("https://example.com/updates/change%20log.html", changelogUrl);
    }
}