using System;
using System.Net;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace AutoUpdaterDotNET.IntegrationTests.Helpers;

/// <summary>
///     A self-signed certificate for 127.0.0.1, which the fake HTTPS and FTPS servers present.
/// </summary>
internal static class TestCertificate
{
    static TestCertificate()
    {
        // .NET deletes the imported key only when the certificate is disposed, and finalizers don't run at exit.
        AppDomain.CurrentDomain.ProcessExit += (_, _) => Instance.Dispose();
    }

    // One certificate serves every test, as creating a key takes a moment.
    public static X509Certificate2 Instance { get; } = Create();

    /// <summary>
    ///     A ServerCertificateValidationCallback that accepts only this certificate.
    /// </summary>
    public static bool Trust(Uri uri, X509Certificate2 certificate, X509Chain chain, SslPolicyErrors errors)
    {
        return certificate?.Thumbprint == Instance.Thumbprint;
    }

    /// <summary>
    ///     A ServerCertificateValidationCallback that rejects every certificate.
    /// </summary>
    public static bool Reject(Uri uri, X509Certificate2 certificate, X509Chain chain, SslPolicyErrors errors)
    {
        return false;
    }

    private static X509Certificate2 Create()
    {
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=127.0.0.1", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var alternativeNames = new SubjectAlternativeNameBuilder();
        alternativeNames.AddIpAddress(IPAddress.Loopback);
        request.CertificateExtensions.Add(alternativeNames.Build());

        using X509Certificate2 certificate =
            request.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddDays(1));

        // SslStream on Windows can't use the key that CreateSelfSigned keeps in memory, so the certificate is
        // loaded again from a PFX.
        byte[] pfx = certificate.Export(X509ContentType.Pfx);
#if NETFRAMEWORK
        return new X509Certificate2(pfx, (string) null, X509KeyStorageFlags.UserKeySet);
#else
        return X509CertificateLoader.LoadPkcs12(pfx, null, X509KeyStorageFlags.UserKeySet);
#endif
    }
}