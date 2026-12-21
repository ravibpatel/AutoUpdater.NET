using AppCastSigner;
using AppCastSigner.Properties;
using AutoUpdaterDotNET.IntegrationTests.Helpers;
using Xunit;

namespace AutoUpdaterDotNET.IntegrationTests.AppCastSigner;

public class UserInterfaceTests
{
    private const string PrivateKeyName = "AppCast.private.pem";
    private const string PublicKeyName = "AppCast.public.txt";

    [Fact]
    public void GetReplaceWarning_PrivateKeyExists_WarnsAboutPrivateKey()
    {
        using var folder = new TempFolder();
        string privateKeyPath = folder.CreateFile(PrivateKeyName, []);

        string warning = UserInterface.GetReplaceWarning(privateKeyPath, folder.GetPath(PublicKeyName));

        Assert.Equal(string.Format(Messages.ReplacePrivateKeyMessage, PrivateKeyName), warning);
    }

    [Fact]
    public void GetReplaceWarning_OnlyPublicKeyExists_WarnsAboutPublicKey()
    {
        using var folder = new TempFolder();
        string publicKeyPath = folder.CreateFile(PublicKeyName, []);

        string warning = UserInterface.GetReplaceWarning(folder.GetPath(PrivateKeyName), publicKeyPath);

        Assert.Equal(string.Format(Messages.ReplacePublicKeyMessage, PublicKeyName), warning);
    }

    [Fact]
    public void GetReplaceWarning_NeitherExists_ReturnsNull()
    {
        using var folder = new TempFolder();

        string warning = UserInterface.GetReplaceWarning(folder.GetPath(PrivateKeyName), folder.GetPath(PublicKeyName));

        Assert.Null(warning);
    }
}