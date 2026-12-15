using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace AutoUpdaterDotNET.Tests;

/// <summary>
///     A new P-384 key that signs AppCast files the way AppCastSigner does.
/// </summary>
internal sealed class TestKey : IDisposable
{
    private readonly ECDsa _key = ECDsa.Create(ECCurve.NamedCurves.nistP384);

    /// <summary>
    ///     The public key in the form AutoUpdater.PublicKey expects: Base64 of the point's X and Y coordinates.
    /// </summary>
    public string PublicKey
    {
        get
        {
            ECPoint point = _key.ExportParameters(false).Q;
            return Convert.ToBase64String(point.X.Concat(point.Y).ToArray());
        }
    }

    public void Dispose()
    {
        _key.Dispose();
    }

    /// <summary>
    ///     Returns the content as UTF-8 with a signature line after it. The content must end with a line break.
    /// </summary>
    public byte[] Sign(string content)
    {
        byte[] data = Encoding.UTF8.GetBytes(content);

        // Like AppCastSigner, the signature leaves out carriage returns.
        byte[] signedContent = data.Where(value => value != '\r').ToArray();
        string signature = Convert.ToBase64String(_key.SignData(signedContent, HashAlgorithmName.SHA384));

        return [.. data, .. Encoding.ASCII.GetBytes($"<!-- AutoUpdater.NET signature: {signature} -->\n")];
    }
}