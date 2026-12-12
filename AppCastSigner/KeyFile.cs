using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using AppCastSigner.Properties;
using AutoUpdaterDotNET;

namespace AppCastSigner;

/// <summary>
///     Creates, loads and uses the ECDSA P-384 key pair that signs AppCast files.
/// </summary>
internal static class KeyFile
{
    public const int MinimumPasswordLength = 8;

    // 600,000 iterations is what OWASP recommends for PBKDF2-HMAC-SHA256.
    private static readonly PbeParameters Encryption =
        new(PbeEncryptionAlgorithm.Aes256Cbc, HashAlgorithmName.SHA256, 600_000);

    // Matches damaged signature lines too, so signing a file again replaces its old line instead of keeping it.
    private static readonly Regex OldSignatureLine = new(@"<!-- AutoUpdater\.NET signature: [^\r\n]*-->[ \t\r\n]*\z");

    public static ECDsa Create()
    {
        return ECDsa.Create(ECCurve.NamedCurves.nistP384);
    }

    // The public key is saved next to the private key, as "name.public.txt" for "name.private.pem".
    public static string GetPublicKeyPath(string privateKeyPath)
    {
        const string privateSuffix = ".private";
        string name = Path.GetFileNameWithoutExtension(privateKeyPath);
        if (name.EndsWith(privateSuffix, StringComparison.OrdinalIgnoreCase))
        {
            name = name[..^privateSuffix.Length];
        }

        return Path.Combine(Path.GetDirectoryName(privateKeyPath) ?? string.Empty, $"{name}.public.txt");
    }

    public static void Save(ECDsa key, string password, string privateKeyPath, string publicKeyPath)
    {
        // The public key is saved first, so a failed save keeps the old private key, which can't be recreated. The
        // private key is encrypted before that, so only writing its file can fail after the public key is replaced.
        string privateKey = key.ExportEncryptedPkcs8PrivateKeyPem(password, Encryption);
        File.WriteAllText(publicKeyPath, GetPublicKey(key));
        try
        {
            File.WriteAllText(privateKeyPath, privateKey);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw new IOException(string.Format(Messages.PrivateKeyNotSavedMessage, exception.Message,
                Path.GetFileName(publicKeyPath)), exception);
        }
    }

    public static ECDsa Load(string path, string password)
    {
        string pem = File.ReadAllText(path);
        var key = ECDsa.Create();
        try
        {
            key.ImportFromEncryptedPem(pem, password);

            // AutoUpdater.NET only accepts P-384 keys, so other keys are refused here rather than at signing.
            using (AppCastSignature.ParsePublicKey(GetPublicKey(key)))
            {
                return key;
            }
        }
        catch (Exception exception) when (exception is CryptographicException or ArgumentException)
        {
            key.Dispose();
            throw new InvalidDataException(Messages.WrongPasswordOrKeyMessage, exception);
        }
    }

    /// <summary>
    ///     Returns the public key as AutoUpdater.PublicKey expects it: Base64 of the point's X and Y coordinates.
    /// </summary>
    public static string GetPublicKey(ECDsa key)
    {
        ECPoint point = key.ExportParameters(false).Q;
        return Convert.ToBase64String([.. point.X, .. point.Y]);
    }

    /// <summary>
    ///     Returns the data without its signature line.
    /// </summary>
    public static byte[] RemoveSignature(byte[] data)
    {
        // Latin-1 turns each byte into one char, so the match's index is also its byte offset.
        Match match = OldSignatureLine.Match(Encoding.Latin1.GetString(data));
        return match.Success ? data[..match.Index] : data;
    }

    /// <summary>
    ///     Replaces the signature line of the data with a new one, keeping the rest of the file and its line breaks.
    /// </summary>
    public static byte[] Sign(byte[] data, ECDsa key)
    {
        string newLine = Array.IndexOf(data, (byte) '\r') >= 0 ? "\r\n" : "\n";
        byte[] content = RemoveSignature(data);

        // The signature goes on its own line, so the signed part must end with a line break.
        content = content is [.., (byte) '\n'] ? content : [.. content, .. Encoding.ASCII.GetBytes(newLine)];

        byte[] signedContent = AppCastSignature.RemoveCarriageReturns(content, content.Length);
        string signature = Convert.ToBase64String(key.SignData(signedContent, HashAlgorithmName.SHA384));
        byte[] signed =
            [.. content, .. Encoding.ASCII.GetBytes($"<!-- AutoUpdater.NET signature: {signature} -->{newLine}")];

        // The result is checked with the library's own code, so a file that AutoUpdater.NET would reject is never saved.
        if (AppCastSignature.Verify(signed, GetPublicKey(key), out _))
        {
            return signed;
        }

        throw new CryptographicException(Messages.SignatureNotVerifiedMessage);
    }
}