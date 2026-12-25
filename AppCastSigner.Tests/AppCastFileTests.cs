using System;
using System.IO;
using System.Text;
using System.Xml;
using AppCastSigner.Properties;
using Xunit;

namespace AppCastSigner.Tests;

public class AppCastFileTests
{
    private const string Version = "2.0.0.0";
    private const string DownloadUrl = "https://example.com/update.zip";
    private const string Md5Checksum = "d41d8cd98f00b204e9800998ecf8427e";

    private const string AppCastXml =
        """
        <?xml version="1.0" encoding="UTF-8"?>
        <item>
          <version>2.0.0.0</version>
          <url>https://example.com/update.zip</url>
          <changelog>https://example.com/changelog.html</changelog>
          <mandatory mode="2" minVersion="1.2.0.0">true</mandatory>
          <executable>bin\MyApp.exe</executable>
          <args>/silent</args>
          <checksum algorithm="MD5">d41d8cd98f00b204e9800998ecf8427e</checksum>
        </item>

        """;

    private static AppCastFile ParseText(string text)
    {
        return AppCastFile.Parse(Encoding.UTF8.GetBytes(text), out _);
    }

    private static AppCastFile CreateValidFile()
    {
        return new AppCastFile { CurrentVersion = Version, DownloadUrl = DownloadUrl };
    }

    [Fact]
    public void Parse_AppCastXml_ReadsEveryElement()
    {
        AppCastFile appCastFile = ParseText(AppCastXml);

        Assert.Equal(Version, appCastFile.CurrentVersion);
        Assert.Equal(DownloadUrl, appCastFile.DownloadUrl);
        Assert.Equal("https://example.com/changelog.html", appCastFile.ChangelogUrl);
        Assert.True(appCastFile.Mandatory.Value);
        Assert.Equal(Mode.ForcedDownload, appCastFile.Mandatory.UpdateMode);
        Assert.Equal("1.2.0.0", appCastFile.Mandatory.MinimumVersion);
        Assert.Equal(@"bin\MyApp.exe", appCastFile.ExecutablePath);
        Assert.Equal("/silent", appCastFile.InstallerArgs);
        Assert.Equal(Md5Checksum, appCastFile.CheckSum.Value);
        Assert.Equal("MD5", appCastFile.CheckSum.HashingAlgorithm);
    }

    [Fact]
    public void Parse_AppCastXml_IsXml()
    {
        AppCastFile.Parse(Encoding.UTF8.GetBytes(AppCastXml), out bool isXml);

        Assert.True(isXml);
    }

    [Fact]
    public void Parse_SignatureLine_IsIgnored()
    {
        string text = AppCastXml + "<!-- AutoUpdater.NET signature: AAAA -->\n";

        AppCastFile appCastFile = ParseText(text);

        Assert.Equal(Version, appCastFile.CurrentVersion);
    }

    [Fact]
    public void Parse_Json_ReturnsNullAndIsNotXml()
    {
        AppCastFile appCastFile = AppCastFile.Parse("{\"version\":\"2.0.0.0\"}"u8.ToArray(), out bool isXml);

        Assert.Null(appCastFile);
        Assert.False(isXml);
    }

    [Fact]
    public void Parse_OtherRootElement_ReturnsNullAndIsXml()
    {
        AppCastFile appCastFile = AppCastFile.Parse("<update><version>2.0.0.0</version></update>"u8.ToArray(),
            out bool isXml);

        Assert.Null(appCastFile);
        Assert.True(isXml);
    }

    [Fact]
    public void Parse_BrokenXml_ThrowsXmlException()
    {
        void Parse()
        {
            ParseText("<item><version>2.0.0.0</item>");
        }

        Assert.Throws<XmlException>(Parse);
    }

    // The text has an é because the encoding check accepts plain ASCII files.
    [Theory]
    [InlineData("<!-- AutoUpdater.NET signature: abc")]
    [InlineData("<item></item>")]
    public void Parse_BrokenXmlAfterItem_ThrowsXmlException(string textAfterItem)
    {
        void Parse()
        {
            ParseText($"<item><args>é</args></item>\n{textAfterItem}");
        }

        Assert.Throws<XmlException>(Parse);
    }

    [Theory]
    [InlineData("<mandatory>yes</mandatory>")]
    [InlineData("<mandatory mode=\"3\">true</mandatory>")]
    public void Parse_InvalidMandatory_ThrowsXmlExceptionAboutMandatory(string mandatory)
    {
        void Parse()
        {
            ParseText($"<item>{mandatory}</item>");
        }

        var exception = Assert.Throws<XmlException>(Parse);
        Assert.Equal(Messages.InvalidMandatoryMessage, exception.Message);
    }

    [Theory]
    [InlineData("utf-16")]
    [InlineData("iso-8859-1")]
    public void Parse_NotUtf8_ThrowsInvalidDataException(string encoding)
    {
        byte[] data = Encoding.GetEncoding(encoding).GetBytes("<item><changelog>é</changelog></item>");

        void Parse()
        {
            AppCastFile.Parse(data, out _);
        }

        var exception = Assert.Throws<InvalidDataException>(Parse);
        Assert.Equal(Messages.NotUtf8Message, exception.Message);
    }

    [Theory]
    [InlineData("iso-8859-1")]
    [InlineData("utf-16")]
    public void Parse_Utf8DeclaringOtherEncoding_ThrowsInvalidDataException(string encoding)
    {
        void Parse()
        {
            ParseText($"<?xml version=\"1.0\" encoding=\"{encoding}\"?><item><args>é</args></item>");
        }

        var exception = Assert.Throws<InvalidDataException>(Parse);
        Assert.Equal(Messages.WrongDeclaredEncodingMessage, exception.Message);
    }

    [Theory]
    [InlineData("<?xml version=\"1.0\" encoding=\"iso-8859-1\"?><item><args>e</args></item>", "e")]
    [InlineData("\uFEFF<?xml version=\"1.0\" encoding=\"iso-8859-1\"?><item><args>é</args></item>", "é")]
    public void Parse_AsciiOrByteOrderMarkDeclaringOtherEncoding_ReadsText(string text, string expected)
    {
        AppCastFile appCastFile = ParseText(text);

        Assert.Equal(expected, appCastFile.InstallerArgs);
    }

    [Fact]
    public void ToXml_ThenParse_KeepsEveryValue()
    {
        AppCastFile original = ParseText(AppCastXml);

        AppCastFile copy = AppCastFile.Parse(original.ToXml(), out _);

        Assert.Equivalent(original, copy, true);
    }

    [Fact]
    public void ToXml_ValidFile_StartsWithUtf8ByteOrderMark()
    {
        byte[] preamble = Encoding.UTF8.Preamble.ToArray();

        byte[] xml = CreateValidFile().ToXml();

        Assert.Equal(preamble, xml[..preamble.Length]);
    }

    [Fact]
    public void ToXml_NullValues_LeavesOutTheirElementsAndNamespaces()
    {
        string xml = Encoding.UTF8.GetString(CreateValidFile().ToXml());

        Assert.DoesNotContain("<changelog", xml);
        Assert.DoesNotContain("<checksum", xml);
        Assert.DoesNotContain("minVersion", xml);
        Assert.DoesNotContain("xmlns", xml);
    }

    [Fact]
    public void ToXml_NormalMode_LeavesOutModeAttribute()
    {
        string xml = Encoding.UTF8.GetString(CreateValidFile().ToXml());

        Assert.Contains("<mandatory>false</mandatory>", xml);
    }

    [Fact]
    public void ToXml_ControlCharacter_ThrowsArgumentException()
    {
        AppCastFile appCastFile = CreateValidFile();
        appCastFile.InstallerArgs = "/silent\u0001";

        void ToXml()
        {
            appCastFile.ToXml();
        }

        Assert.Throws<ArgumentException>(ToXml);
    }

    [Fact]
    public void Validate_ValidFile_DoesNotThrow()
    {
        AppCastFile appCastFile = ParseText(AppCastXml);

        Exception exception = Record.Exception(appCastFile.Validate);

        Assert.Null(exception);
    }

    [Fact]
    public void Validate_RelativeUrlWithoutChecksum_DoesNotThrow()
    {
        var appCastFile = new AppCastFile { CurrentVersion = Version, DownloadUrl = "update.zip" };

        Exception exception = Record.Exception(appCastFile.Validate);

        Assert.Null(exception);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("2")]
    [InlineData("two")]
    public void Validate_InvalidVersion_ThrowsInvalidDataExceptionAboutVersion(string version)
    {
        AppCastFile appCastFile = CreateValidFile();
        appCastFile.CurrentVersion = version;

        Action validate = appCastFile.Validate;

        var exception = Assert.Throws<InvalidDataException>(validate);
        Assert.Equal(Messages.InvalidFileVersionMessage, exception.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("https://")]
    public void Validate_InvalidUrl_ThrowsInvalidDataExceptionAboutUrl(string url)
    {
        AppCastFile appCastFile = CreateValidFile();
        appCastFile.DownloadUrl = url;

        Action validate = appCastFile.Validate;

        var exception = Assert.Throws<InvalidDataException>(validate);
        Assert.Equal(Messages.InvalidFileUrlMessage, exception.Message);
    }

    [Fact]
    public void Validate_InvalidChangelogUrl_ThrowsInvalidDataExceptionAboutChangelog()
    {
        AppCastFile appCastFile = CreateValidFile();
        appCastFile.ChangelogUrl = "https://";

        Action validate = appCastFile.Validate;

        var exception = Assert.Throws<InvalidDataException>(validate);
        Assert.Equal(Messages.InvalidFileChangelogUrlMessage, exception.Message);
    }

    [Fact]
    public void Validate_InvalidMinimumVersion_ThrowsInvalidDataExceptionAboutMinimumVersion()
    {
        AppCastFile appCastFile = CreateValidFile();
        appCastFile.Mandatory.MinimumVersion = "one";

        Action validate = appCastFile.Validate;

        var exception = Assert.Throws<InvalidDataException>(validate);
        Assert.Equal(Messages.InvalidFileMinimumVersionMessage, exception.Message);
    }

    [Fact]
    public void Validate_ExecutableOutsideInstallationFolder_ThrowsInvalidDataExceptionAboutExecutable()
    {
        AppCastFile appCastFile = CreateValidFile();
        appCastFile.ExecutablePath = @"..\MyApp.exe";

        Action validate = appCastFile.Validate;

        var exception = Assert.Throws<InvalidDataException>(validate);
        Assert.Equal(Messages.InvalidFileExecutableMessage, exception.Message);
    }

    [Fact]
    public void Validate_UnsupportedChecksumAlgorithm_ThrowsInvalidDataExceptionAboutAlgorithm()
    {
        AppCastFile appCastFile = CreateValidFile();
        appCastFile.CheckSum = new CheckSum { Value = Md5Checksum, HashingAlgorithm = "CRC32" };

        Action validate = appCastFile.Validate;

        var exception = Assert.Throws<InvalidDataException>(validate);
        Assert.Equal(Messages.ChecksumAlgorithmNotSupportedMessage, exception.Message);
    }

    [Fact]
    public void Validate_ChecksumOfWrongLength_ThrowsInvalidDataExceptionNamingAlgorithm()
    {
        AppCastFile appCastFile = CreateValidFile();
        appCastFile.CheckSum = new CheckSum { Value = Md5Checksum, HashingAlgorithm = "SHA256" };

        Action validate = appCastFile.Validate;

        var exception = Assert.Throws<InvalidDataException>(validate);
        Assert.Equal(string.Format(Messages.InvalidFileChecksumMessage, "SHA256"), exception.Message);
    }

    [Theory]
    [InlineData("https://example.com/update.zip")]
    [InlineData(" https://example.com/update.zip ")]
    [InlineData("update.zip")]
    [InlineData("../downloads/update.zip")]
    [InlineData("update file.zip")]
    [InlineData("/data/样例.zip")]
    [InlineData("/data/%E6%A0%B7%E4%BE%8B.zip")]
    [InlineData(@"\\server\share\update.zip")]
    public void IsUrl_AbsoluteOrRelativeUrl_ReturnsTrue(string text)
    {
        bool isUrl = AppCastFile.IsUrl(text);

        Assert.True(isUrl);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("https://")]
    [InlineData("https:/example.com/update.zip")]
    public void IsUrl_NoUrl_ReturnsFalse(string text)
    {
        bool isUrl = AppCastFile.IsUrl(text);

        Assert.False(isUrl);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("MyApp.exe")]
    [InlineData(" MyApp.exe ")]
    [InlineData(@"bin\MyApp.exe")]
    [InlineData("bin/MyApp.exe")]
    [InlineData(@"bin\..\MyApp.exe")]
    public void IsInsideInstallationFolder_EmptyOrPathInsideFolder_ReturnsTrue(string path)
    {
        bool isInside = AppCastFile.IsInsideInstallationFolder(path);

        Assert.True(isInside);
    }

    [Theory]
    [InlineData(@"..\MyApp.exe")]
    [InlineData(@"bin\..\..\MyApp.exe")]
    [InlineData(@"C:\Windows\notepad.exe")]
    [InlineData(@"\Windows\notepad.exe")]
    [InlineData(@"C:notepad.exe")]
    [InlineData(@"\\server\share\MyApp.exe")]
    [InlineData("My\"App.exe")]
    [InlineData("My*App.exe")]
    public void IsInsideInstallationFolder_PathOutsideFolderOrInvalid_ReturnsFalse(string path)
    {
        bool isInside = AppCastFile.IsInsideInstallationFolder(path);

        Assert.False(isInside);
    }

    [Theory]
    [InlineData(Md5Checksum, "MD5")]
    [InlineData(" D41D8CD98F00B204E9800998ECF8427E ", "MD5")]
    [InlineData("da39a3ee5e6b4b0d3255bfef95601890afd80709", "SHA1")]
    public void IsChecksum_HexOfAlgorithmsLength_ReturnsTrue(string checksum, string algorithm)
    {
        bool isChecksum = AppCastFile.IsChecksum(checksum, algorithm);

        Assert.True(isChecksum);
    }

    [Theory]
    [InlineData(Md5Checksum, "SHA1")]
    [InlineData("z41d8cd98f00b204e9800998ecf8427e", "MD5")]
    public void IsChecksum_WrongLengthOrNotHex_ReturnsFalse(string checksum, string algorithm)
    {
        bool isChecksum = AppCastFile.IsChecksum(checksum, algorithm);

        Assert.False(isChecksum);
    }

    [Theory]
    [InlineData(32, "MD5")]
    [InlineData(40, "SHA1")]
    [InlineData(64, "SHA256")]
    [InlineData(96, "SHA384")]
    [InlineData(128, "SHA512")]
    [InlineData(10, "SHA256")]
    public void GetAlgorithm_NoAttribute_PicksAlgorithmByLength(int length, string expected)
    {
        var checkSum = new CheckSum { Value = new string('0', length) };

        string algorithm = checkSum.GetAlgorithm();

        Assert.Equal(expected, algorithm);
    }

    [Fact]
    public void GetAlgorithm_Attribute_ReturnsItTrimmedInUpperCase()
    {
        var checkSum = new CheckSum { Value = Md5Checksum, HashingAlgorithm = " sha512 " };

        string algorithm = checkSum.GetAlgorithm();

        Assert.Equal("SHA512", algorithm);
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData(" ", false)]
    [InlineData(Md5Checksum, true)]
    public void HasChecksum_ChecksumValue_ReturnsWhetherItHasText(string value, bool expected)
    {
        AppCastFile appCastFile = CreateValidFile();
        appCastFile.CheckSum = new CheckSum { Value = value };

        bool hasChecksum = appCastFile.HasChecksum();

        Assert.Equal(expected, hasChecksum);
    }

    [Fact]
    public void HasChecksum_NoChecksumElement_ReturnsFalse()
    {
        bool hasChecksum = CreateValidFile().HasChecksum();

        Assert.False(hasChecksum);
    }

    [Theory]
    [InlineData(true, Mode.ForcedDownload, true)]
    [InlineData(false, Mode.ForcedDownload, false)]
    [InlineData(true, Mode.Forced, false)]
    [InlineData(true, Mode.Normal, false)]
    public void IsForcedDownload_MandatoryAndMode_ReturnsWhetherBothApply(bool mandatory, Mode mode, bool expected)
    {
        AppCastFile appCastFile = CreateValidFile();
        appCastFile.Mandatory = new Mandatory { Value = mandatory, UpdateMode = mode };

        bool isForcedDownload = appCastFile.IsForcedDownload();

        Assert.Equal(expected, isForcedDownload);
    }
}