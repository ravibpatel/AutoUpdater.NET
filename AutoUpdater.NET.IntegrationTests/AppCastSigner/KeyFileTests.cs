using System.IO;
using System.Security.Cryptography;
using System.Text;
using AppCastSigner;
using AppCastSigner.Properties;
using AutoUpdaterDotNET.IntegrationTests.Helpers;
using AutoUpdaterDotNET.Tests;
using Xunit;

namespace AutoUpdaterDotNET.IntegrationTests.AppCastSigner;

public class KeyFileTests
{
    private const string Password = "password";
    private const string PrivateKeyName = "AppCast.private.pem";
    private const string PublicKeyName = "AppCast.public.txt";
    private const string AppCastName = "update.xml";
    private const string Version = "2.0.0.0";

    // The SHA256 of the ASCII text "update". AutoUpdater.NET rejects a signed AppCast without a checksum.
    private const string Checksum = "2937013f2181810606b2a799b05bda2849f3e369a20982a4138f0e0a55984ce4";

    [Fact]
    public void Save_NewKey_WritesPublicKeyFile()
    {
        using var folder = new TempFolder();
        using ECDsa key = KeyFile.Create();

        KeyFile.Save(key, Password, folder.GetPath(PrivateKeyName), folder.GetPath(PublicKeyName));

        Assert.Equal(KeyFile.GetPublicKey(key), File.ReadAllText(folder.GetPath(PublicKeyName)));
    }

    [Fact]
    public void Load_SavedKey_ReturnsSameKey()
    {
        using var folder = new TempFolder();
        using ECDsa key = KeyFile.Create();
        KeyFile.Save(key, Password, folder.GetPath(PrivateKeyName), folder.GetPath(PublicKeyName));

        using ECDsa loadedKey = KeyFile.Load(folder.GetPath(PrivateKeyName), Password);

        Assert.Equal(KeyFile.GetPublicKey(key), KeyFile.GetPublicKey(loadedKey));
    }

    [Fact]
    public void Load_WrongPassword_ThrowsInvalidDataException()
    {
        using var folder = new TempFolder();
        using ECDsa key = KeyFile.Create();
        string path = folder.GetPath(PrivateKeyName);
        KeyFile.Save(key, Password, path, folder.GetPath(PublicKeyName));

        void Load()
        {
            KeyFile.Load(path, "wrong");
        }

        var exception = Assert.Throws<InvalidDataException>(Load);
        Assert.Equal(Messages.WrongPasswordOrKeyMessage, exception.Message);
    }

    [Fact]
    public void Load_FileIsNoKey_ThrowsInvalidDataException()
    {
        using var folder = new TempFolder();
        string path = folder.CreateFile(PrivateKeyName, "not a key"u8.ToArray());

        void Load()
        {
            KeyFile.Load(path, Password);
        }

        var exception = Assert.Throws<InvalidDataException>(Load);
        Assert.Equal(Messages.WrongPasswordOrKeyMessage, exception.Message);
    }

    [Fact]
    public void Load_KeyOnOtherCurve_ThrowsInvalidDataException()
    {
        using var folder = new TempFolder();
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        string pem = key.ExportEncryptedPkcs8PrivateKeyPem(Password,
            new PbeParameters(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 1));
        string path = folder.CreateFile(PrivateKeyName, Encoding.ASCII.GetBytes(pem));

        void Load()
        {
            KeyFile.Load(path, Password);
        }

        var exception = Assert.Throws<InvalidDataException>(Load);
        Assert.Equal(Messages.WrongPasswordOrKeyMessage, exception.Message);
    }

    [Fact]
    public void Save_PrivateKeyPathIsFolder_ThrowsIOExceptionAfterSavingPublicKey()
    {
        using var folder = new TempFolder();
        string privateKeyPath = folder.GetPath(PrivateKeyName);
        string publicKeyPath = folder.GetPath(PublicKeyName);
        Directory.CreateDirectory(privateKeyPath);
        using ECDsa key = KeyFile.Create();

        void Save()
        {
            KeyFile.Save(key, Password, privateKeyPath, publicKeyPath);
        }

        Assert.Throws<IOException>(Save);
        Assert.True(File.Exists(publicKeyPath));
    }

    [Fact]
    public void Sign_AppCastFile_AutoUpdaterAcceptsIt()
    {
        using var settings = new AutoUpdaterSettings();
        using ECDsa key = KeyFile.Create();
        using var server = new FakeHttpServer();
        server.Responses[$"/{AppCastName}"] = FakeHttpServer.Ok(KeyFile.Sign(Encoding.UTF8.GetBytes(
            $"<item><version>{Version}</version><url>https://example.com/update.zip</url>" +
            $"<checksum>{Checksum}</checksum></item>"), key));
        settings.Builder.WithPublicKey(KeyFile.GetPublicKey(key));

        UpdateInfoEventArgs report = settings.Check(server.GetUrl($"/{AppCastName}"));

        Assert.Null(report.Error);
        Assert.Equal(Version, report.CurrentVersion);
    }
}