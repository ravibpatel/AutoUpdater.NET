using System;
using System.Text;
using Xunit;

namespace AutoUpdaterDotNET.Tests;

public class AppCastSignatureTests
{
    private const string Content = "<item>\n  <version>2.0.0.0</version>\n</item>\n";
    private const int P384PublicKeyLength = 96;

    private static byte[] Append(byte[] data, string text)
    {
        return [.. data, .. Encoding.UTF8.GetBytes(text)];
    }

    [Fact]
    public void Verify_SignedData_ReturnsTrue()
    {
        using var key = new TestKey();
        byte[] data = key.Sign(Content);

        bool verified = AppCastSignature.Verify(data, key.PublicKey, out _);

        Assert.True(verified);
    }

    [Fact]
    public void Verify_SignedData_ReturnsContentWithoutSignatureLine()
    {
        using var key = new TestKey();
        byte[] data = key.Sign(Content);

        AppCastSignature.Verify(data, key.PublicKey, out byte[] signedContent);

        Assert.Equal(Content, Encoding.UTF8.GetString(signedContent));
    }

    [Fact]
    public void Verify_UnsignedData_ReturnsFalse()
    {
        using var key = new TestKey();

        bool verified = AppCastSignature.Verify(Encoding.UTF8.GetBytes(Content), key.PublicKey, out _);

        Assert.False(verified);
    }

    [Fact]
    public void Verify_ChangedContent_ReturnsFalse()
    {
        using var key = new TestKey();
        byte[] data = key.Sign(Content);
        data[Content.IndexOf('2')] = (byte) '9';

        bool verified = AppCastSignature.Verify(data, key.PublicKey, out _);

        Assert.False(verified);
    }

    [Fact]
    public void Verify_OtherKey_ReturnsFalse()
    {
        using var key = new TestKey();
        using var otherKey = new TestKey();
        byte[] data = key.Sign(Content);

        bool verified = AppCastSignature.Verify(data, otherKey.PublicKey, out _);

        Assert.False(verified);
    }

    [Fact]
    public void Verify_LineEndingsChangedToCrLf_ReturnsTrue()
    {
        using var key = new TestKey();
        string signed = Encoding.UTF8.GetString(key.Sign(Content));
        byte[] data = Encoding.UTF8.GetBytes(signed.Replace("\n", "\r\n"));

        bool verified = AppCastSignature.Verify(data, key.PublicKey, out _);

        Assert.True(verified);
    }

    [Theory]
    [InlineData("<item />\n")]
    [InlineData("x")]
    public void Verify_TextAfterSignatureLine_ReturnsFalse(string text)
    {
        using var key = new TestKey();
        byte[] data = Append(key.Sign(Content), text);

        bool verified = AppCastSignature.Verify(data, key.PublicKey, out _);

        Assert.False(verified);
    }

    [Fact]
    public void Verify_WhitespaceAfterSignatureLine_ReturnsTrue()
    {
        using var key = new TestKey();
        byte[] data = Append(key.Sign(Content), " \t\r\n\n");

        bool verified = AppCastSignature.Verify(data, key.PublicKey, out _);

        Assert.True(verified);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("not Base64")]
    [InlineData("AAAA")]
    public void Verify_InvalidPublicKey_ThrowsArgumentException(string publicKey)
    {
        byte[] data = Encoding.UTF8.GetBytes(Content);

        void Verify()
        {
            AppCastSignature.Verify(data, publicKey, out _);
        }

        Assert.Throws<ArgumentException>(Verify);
    }

    [Fact]
    public void Verify_PointNotOnCurve_ThrowsArgumentException()
    {
        string publicKey = Convert.ToBase64String(new byte[P384PublicKeyLength]);
        byte[] data = Encoding.UTF8.GetBytes(Content);

        void Verify()
        {
            AppCastSignature.Verify(data, publicKey, out _);
        }

        Assert.Throws<ArgumentException>(Verify);
    }
}