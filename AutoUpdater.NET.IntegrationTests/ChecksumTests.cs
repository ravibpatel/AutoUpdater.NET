using System;
using System.Text;
using AutoUpdaterDotNET.IntegrationTests.Helpers;
using AutoUpdaterDotNET.Properties;
using Xunit;

namespace AutoUpdaterDotNET.IntegrationTests;

public class ChecksumTests
{
    // Checksums of the ASCII text "update".
    private const string Md5 = "3ac340832f29c11538fbe2d6f75e8bcc";
    private const string Sha1 = "0a25ba5991316bdda4a9b3abcee2106016df28a0";
    private const string Sha256 = "2937013f2181810606b2a799b05bda2849f3e369a20982a4138f0e0a55984ce4";

    private const string Sha384 =
        "db44d9e8f4a4d310fd15747261d942ce711a21babe0b9bff95b0a223c20251bc294331652c9520f19658bf06d432a9bf";

    private const string Sha512 =
        "fed220c5d0a7c07ef1e4f4ee74917294d5cc879ebb03060dbe17eeea258a04f55cdb6b89fb3bbf705c0cc15fb8e40db3e09d51232573017941d002c1393a65dd";

    private static void CompareChecksum(string value, string algorithm)
    {
        using var folder = new TempFolder();
        string path = folder.CreateFile("update.zip", Encoding.ASCII.GetBytes("update"));

        DownloadUpdateDialog.CompareChecksum(path, new CheckSum { Value = value, HashingAlgorithm = algorithm });
    }

    [Theory]
    [InlineData(Md5, "MD5")]
    [InlineData(Sha1, "SHA1")]
    [InlineData(Sha256, "SHA256")]
    [InlineData(Sha384, "SHA384")]
    [InlineData(Sha512, "SHA512")]
    [InlineData(Sha256, " sha256 ")]
    public void CompareChecksum_MatchingChecksumOfNamedAlgorithm_DoesNotThrow(string value, string algorithm)
    {
        Exception exception = Record.Exception(() => CompareChecksum(value, algorithm));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData(Md5)]
    [InlineData(Sha1)]
    [InlineData(Sha256)]
    [InlineData(Sha384)]
    [InlineData(Sha512)]
    public void CompareChecksum_NoAlgorithm_PicksItByLength(string value)
    {
        Exception exception = Record.Exception(() => CompareChecksum(value, null));

        Assert.Null(exception);
    }

    [Fact]
    public void CompareChecksum_UpperCaseChecksumOnOwnLine_DoesNotThrow()
    {
        Exception exception = Record.Exception(() => CompareChecksum($"\n    {Sha256.ToUpperInvariant()}\n", "SHA256"));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData("0000000000000000000000000000000000000000000000000000000000000000", "SHA256")]
    [InlineData(Md5, "SHA256")]
    [InlineData("1234", null)]
    public void CompareChecksum_ChecksumDiffers_ThrowsIntegrityCheckFailure(string value, string algorithm)
    {
        void Compare()
        {
            CompareChecksum(value, algorithm);
        }

        var exception = Assert.Throws<Exception>(Compare);
        Assert.Equal(Resources.FileIntegrityCheckFailedMessage, exception.Message);
    }

    [Fact]
    public void CompareChecksum_UnsupportedAlgorithm_ThrowsNotSupportedException()
    {
        void Compare()
        {
            CompareChecksum(Sha256, "CRC32");
        }

        Assert.Throws<NotSupportedException>(Compare);
    }
}