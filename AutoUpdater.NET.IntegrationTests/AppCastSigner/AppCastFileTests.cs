using System.Security.Cryptography;
using System.Text;
using System.Xml;
using AppCastSigner;
using AppCastSigner.Properties;
using AutoUpdaterDotNET.IntegrationTests.Helpers;
using Xunit;

namespace AutoUpdaterDotNET.IntegrationTests.AppCastSigner;

public class AppCastFileTests
{
    private const string AppCastName = "update.xml";
    private const string Version = "2.0.0.0";

    private const string AppCast =
        $"<item><version>{Version}</version><url>https://example.com/update.zip</url></item>\n";

    [Fact]
    public void Load_Utf16WithDeclaration_ReadsIt()
    {
        using var folder = new TempFolder();
        string path = folder.CreateFile(AppCastName, [
            .. Encoding.Unicode.GetPreamble(),
            .. Encoding.Unicode.GetBytes("<?xml version=\"1.0\" encoding=\"utf-16\"?>" + AppCast)
        ]);

        AppCastFile appCastFile = AppCastFile.Load(path);

        Assert.Equal(Version, appCastFile.CurrentVersion);
    }

    [Fact]
    public void Load_SignedFile_IgnoresSignatureLine()
    {
        using var folder = new TempFolder();
        using ECDsa key = KeyFile.Create();
        string path = folder.CreateFile(AppCastName, KeyFile.Sign(Encoding.UTF8.GetBytes(AppCast), key));

        AppCastFile appCastFile = AppCastFile.Load(path);

        Assert.Equal(Version, appCastFile.CurrentVersion);
    }

    [Fact]
    public void Load_OtherRootElement_ThrowsXmlException()
    {
        using var folder = new TempFolder();
        string path = folder.CreateFile(AppCastName, "<update />"u8.ToArray());

        void Load()
        {
            AppCastFile.Load(path);
        }

        var exception = Assert.Throws<XmlException>(Load);
        Assert.Equal(Messages.NotAppCastMessage, exception.Message);
    }
}