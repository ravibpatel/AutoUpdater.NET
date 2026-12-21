using System;
using System.IO;
using System.Security.Cryptography;
using System.Xml;
using AppCastSigner.Properties;

namespace AppCastSigner;

/// <summary>
///     The questions and error handling that AppCastSigner and AppCastSigner.Cli share.
/// </summary>
internal static class UserInterface
{
    // A public key is saved next to its private key, so the private key's warning covers both files. Returns null
    // when neither file exists.
    public static string GetReplaceWarning(string privateKeyPath, string publicKeyPath)
    {
        if (File.Exists(privateKeyPath))
        {
            return string.Format(Messages.ReplacePrivateKeyMessage, Path.GetFileName(privateKeyPath));
        }

        return File.Exists(publicKeyPath)
            ? string.Format(Messages.ReplacePublicKeyMessage, Path.GetFileName(publicKeyPath))
            : null;
    }

    // A required update with "Mode.ForcedDownload" ignores OpenDownloadPage, so signed apps always reject it without a
    // checksum.
    public static string GetMissingChecksumMessage(AppCastFile appCastFile)
    {
        string reason = appCastFile.IsForcedDownload()
            ? Messages.MissingChecksumForcedDownloadMessage
            : Messages.MissingChecksumMessage;

        return string.Format(Messages.SaveAnywayMessage, reason);
    }

    // A bad file, path, key or password causes these errors, so the tools show them instead of crashing.
    public static bool IsUserError(Exception exception)
    {
        return exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException
            or InvalidDataException or XmlException or CryptographicException;
    }
}