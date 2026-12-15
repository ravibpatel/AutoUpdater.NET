using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AutoUpdaterDotNET;
using Xunit;

namespace AppCastSigner.Tests;

public class KeyFileTests
{
    private const string Content = "<item>\n  <version>2.0.0.0</version>\n</item>\n";
    private const string SignatureLinePattern = @"<!-- AutoUpdater\.NET signature: [A-Za-z0-9+/=]+ -->";

    private static string SignText(string text, ECDsa key)
    {
        return Encoding.UTF8.GetString(KeyFile.Sign(Encoding.UTF8.GetBytes(text), key));
    }

    [Theory]
    [InlineData(@"C:\Keys\MyApp.private.pem", @"C:\Keys\MyApp.public.txt")]
    [InlineData(@"C:\Keys\MyApp.PRIVATE.pem", @"C:\Keys\MyApp.public.txt")]
    [InlineData(@"C:\Keys\MyApp.pem", @"C:\Keys\MyApp.public.txt")]
    [InlineData(@"C:\Keys\MyApp", @"C:\Keys\MyApp.public.txt")]
    [InlineData("MyApp.private.pem", "MyApp.public.txt")]
    public void GetPublicKeyPath_PrivateKeyPath_ReturnsPublicKeyNextToIt(string privateKeyPath, string expected)
    {
        string publicKeyPath = KeyFile.GetPublicKeyPath(privateKeyPath);

        Assert.Equal(expected, publicKeyPath);
    }

    [Fact]
    public void GetPublicKey_NewKey_ReturnsKeyThatAutoUpdaterAccepts()
    {
        using ECDsa key = KeyFile.Create();

        string publicKey = KeyFile.GetPublicKey(key);

        using ECDsa parsedKey = AppCastSignature.ParsePublicKey(publicKey);
        Assert.Equal(key.ExportParameters(false).Q.X, parsedKey.ExportParameters(false).Q.X);
    }

    [Fact]
    public void Sign_UnsignedData_AutoUpdaterVerifiesIt()
    {
        using ECDsa key = KeyFile.Create();

        byte[] signed = KeyFile.Sign(Encoding.UTF8.GetBytes(Content), key);

        Assert.True(AppCastSignature.Verify(signed, KeyFile.GetPublicKey(key), out _));
    }

    [Fact]
    public void Sign_UnsignedData_AddsSignatureLineAfterContent()
    {
        using ECDsa key = KeyFile.Create();

        string signed = SignText(Content, key);

        Assert.Matches($"^{Regex.Escape(Content)}{SignatureLinePattern}\n$", signed);
    }

    [Fact]
    public void Sign_NoLineBreakAtEnd_AddsOneBeforeSignatureLine()
    {
        using ECDsa key = KeyFile.Create();

        string signed = SignText("<item />", key);

        Assert.StartsWith("<item />\n<!-- ", signed);
    }

    [Fact]
    public void Sign_CrLfLineBreaks_EndsSignatureLineWithCrLf()
    {
        using ECDsa key = KeyFile.Create();

        string signed = SignText("<item>\r\n</item>", key);

        Assert.Matches($"^<item>\r\n</item>\r\n{SignatureLinePattern}\r\n$", signed);
    }

    [Fact]
    public void Sign_SignedData_ReplacesSignatureLine()
    {
        using ECDsa key = KeyFile.Create();
        string signed = SignText(Content, key);

        string signedAgain = SignText(signed, key);

        Assert.Single(Regex.Matches(signedAgain, SignatureLinePattern));
    }

    [Fact]
    public void Sign_DataSignedWithOtherKey_NewKeyVerifiesIt()
    {
        using ECDsa oldKey = KeyFile.Create();
        using ECDsa newKey = KeyFile.Create();
        byte[] signed = KeyFile.Sign(Encoding.UTF8.GetBytes(Content), oldKey);

        byte[] signedAgain = KeyFile.Sign(signed, newKey);

        Assert.True(AppCastSignature.Verify(signedAgain, KeyFile.GetPublicKey(newKey), out _));
    }

    [Fact]
    public void Sign_DamagedSignatureLine_ReplacesIt()
    {
        using ECDsa key = KeyFile.Create();

        string signed = SignText(Content + "<!-- AutoUpdater.NET signature: damaged -->\n", key);

        Assert.Matches($"^{Regex.Escape(Content)}{SignatureLinePattern}\n$", signed);
    }

    [Fact]
    public void RemoveSignature_SignedData_ReturnsContent()
    {
        using ECDsa key = KeyFile.Create();
        byte[] signed = KeyFile.Sign(Encoding.UTF8.GetBytes(Content), key);

        byte[] content = KeyFile.RemoveSignature(signed);

        Assert.Equal(Content, Encoding.UTF8.GetString(content));
    }

    [Fact]
    public void RemoveSignature_UnsignedData_ReturnsData()
    {
        byte[] data = Encoding.UTF8.GetBytes(Content);

        byte[] content = KeyFile.RemoveSignature(data);

        Assert.Equal(data, content);
    }
}