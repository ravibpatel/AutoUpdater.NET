using System;
using System.IO;
using System.Security.Cryptography;
using System.Xml;
using AppCastSigner.Properties;
using Xunit;

namespace AppCastSigner.Tests;

public class UserInterfaceTests
{
    [Fact]
    public void GetMissingChecksumMessage_ForcedDownload_ExplainsThatAppsRejectIt()
    {
        var appCastFile = new AppCastFile
            { Mandatory = new Mandatory { Value = true, UpdateMode = Mode.ForcedDownload } };

        string message = UserInterface.GetMissingChecksumMessage(appCastFile);

        Assert.Equal(string.Format(Messages.SaveAnywayMessage, Messages.MissingChecksumForcedDownloadMessage), message);
    }

    [Fact]
    public void GetMissingChecksumMessage_NotForcedDownload_ExplainsDownloadPageExemption()
    {
        var appCastFile = new AppCastFile();

        string message = UserInterface.GetMissingChecksumMessage(appCastFile);

        Assert.Equal(string.Format(Messages.SaveAnywayMessage, Messages.MissingChecksumMessage), message);
    }

    [Theory]
    [InlineData(typeof(IOException))]
    [InlineData(typeof(FileNotFoundException))]
    [InlineData(typeof(UnauthorizedAccessException))]
    [InlineData(typeof(ArgumentException))]
    [InlineData(typeof(NotSupportedException))]
    [InlineData(typeof(InvalidDataException))]
    [InlineData(typeof(XmlException))]
    [InlineData(typeof(CryptographicException))]
    public void IsUserError_ErrorFromFileKeyOrPassword_ReturnsTrue(Type exceptionType)
    {
        var exception = (Exception) Activator.CreateInstance(exceptionType);

        bool isUserError = UserInterface.IsUserError(exception);

        Assert.True(isUserError);
    }

    [Theory]
    [InlineData(typeof(NullReferenceException))]
    [InlineData(typeof(InvalidOperationException))]
    public void IsUserError_ProgrammingError_ReturnsFalse(Type exceptionType)
    {
        var exception = (Exception) Activator.CreateInstance(exceptionType);

        bool isUserError = UserInterface.IsUserError(exception);

        Assert.False(isUserError);
    }
}