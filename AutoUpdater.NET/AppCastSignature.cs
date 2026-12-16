using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace AutoUpdaterDotNET;

/// <summary>
///     Checks the ECDSA P-384 signature on the last line of an AppCast file. AppCastSigner compiles this file too, so it
///     checks every file it signs the same way AutoUpdater.NET does.
/// </summary>
internal static class AppCastSignature
{
    private const int CoordinateSize = 48;

    // Latin-1 turns each byte into one char and back, so a match's index is also its byte offset.
    private static readonly Encoding Latin1 = Encoding.GetEncoding(28591);

    // A P-384 signature is 96 bytes, which is 128 Base64 characters without padding. Only whitespace may follow the line.
    private static readonly Regex SignatureLine =
        new(@"<!-- AutoUpdater\.NET signature: ([A-Za-z0-9+/]{128}) -->[ \t\r\n]*\z");

    /// <summary>
    ///     Checks the signature on the last line of the data, and returns the signed part before it.
    /// </summary>
    internal static bool Verify(byte[] data, string publicKey, out byte[] signedContent)
    {
        using ECDsa key = ParsePublicKey(publicKey);
        Match match = SignatureLine.Match(Latin1.GetString(data));
        signedContent = RemoveCarriageReturns(data, match.Index);
        return match.Success && key.VerifyData(signedContent, Convert.FromBase64String(match.Groups[1].Value),
            HashAlgorithmName.SHA384);
    }

    /// <summary>
    ///     Returns the first bytes of the data without carriage returns, which are left out of the signature because Git
    ///     and FTP uploads often change line endings.
    /// </summary>
    internal static byte[] RemoveCarriageReturns(byte[] data, int length)
    {
        return [.. data.Take(length).Where(value => value != '\r')];
    }

    /// <summary>
    ///     Reads a public key given as Base64 of the P-384 point's X and Y coordinates.
    /// </summary>
    internal static ECDsa ParsePublicKey(string publicKey)
    {
        try
        {
            byte[] point = Convert.FromBase64String(publicKey ?? string.Empty);
            return ECDsa.Create(new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP384,
                Q = new ECPoint
                {
                    X = [.. point.Take(CoordinateSize)],
                    Y = [.. point.Skip(CoordinateSize)]
                }
            });
        }
        // A key that isn't 96 bytes fails with CryptographicException, as X and Y then differ in length. Windows
        // reports an empty key or a point that isn't on the curve as PlatformNotSupportedException.
        catch (Exception exception) when (exception is FormatException or CryptographicException
                                              or PlatformNotSupportedException)
        {
            throw new ArgumentException(
                "The public key must be the ECDSA P-384 public key created by AppCastSigner.",
                exception
            );
        }
    }
}