using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Security;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AutoUpdaterDotNET.Properties;
using FluentFTP;
#if !NETFRAMEWORK
using System.Security.Authentication;
#endif

namespace AutoUpdaterDotNET;

/// <summary>
///     Downloads the AppCast and the update over HTTP(S) or FTP(S), or from a file URL.
/// </summary>
internal sealed class Downloader(IAuthentication authentication)
{
    // A handler's settings can't change after its first request, so each authentication object gets its own client.
    // The table holds its keys weakly, so a client goes away with the authentication object it was made for.
    private static readonly ConditionalWeakTable<object, HttpClient> HttpClients = new();

    private static readonly object NoAuthentication = new();

    /// <summary>
    ///     URL of the last download after any redirects.
    /// </summary>
    public Uri ResponseUri { get; private set; }

    /// <summary>
    ///     Content-Disposition header of the last HTTP response, or null if it had none.
    /// </summary>
    public string ContentDisposition { get; private set; }

    /// <summary>
    ///     Encoding named by the charset of the last HTTP response, or null if it named none that .NET knows.
    /// </summary>
    public Encoding Encoding { get; private set; }

    public byte[] DownloadData(Uri uri)
    {
        // The download runs on the thread pool, so a synchronous check on a UI thread can't deadlock waiting for it.
        return Task.Run(async () =>
        {
            // The timeout covers the whole AppCast, so a server that stalls after the headers can't hang the check.
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(100));
            using var stream = new MemoryStream();

            try
            {
                // .NET Framework can only abort a request while SendAsync runs, so SendAsync reads the whole body.
                await DownloadAsync(uri, stream, null, HttpCompletionOption.ResponseContentRead, timeout.Token)
                    .ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not WebException && timeout.IsCancellationRequested)
            {
                throw new WebException(Resources.OperationTimedOutMessage, exception, WebExceptionStatus.Timeout, null);
            }

            return stream.ToArray();
        }).GetAwaiter().GetResult();
    }

    public async Task DownloadFileAsync(Uri uri, string path, IProgress<(long BytesReceived, long TotalBytes)> progress,
        CancellationToken token)
    {
        // FileShare.Delete lets the dialog delete the file while a cancelled download is still stopping.
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.Delete, 4096, true);

        // Streaming the body shows progress as it arrives and keeps a large update out of memory.
        await DownloadAsync(uri, stream, progress, HttpCompletionOption.ResponseHeadersRead, token)
            .ConfigureAwait(false);
    }

    private async Task DownloadAsync(Uri uri, Stream destination,
        IProgress<(long BytesReceived, long TotalBytes)> progress, HttpCompletionOption completionOption,
        CancellationToken token)
    {
        ResponseUri = uri;
        ContentDisposition = null;
        Encoding = null;

        try
        {
            if (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            {
                await DownloadOverHttpAsync(uri, destination, progress, completionOption, token)
                    .ConfigureAwait(false);
            }
            else if (uri.Scheme is "ftp" or "ftps" or "ftpes")
            {
                await DownloadOverFtpAsync(uri, destination, progress, token).ConfigureAwait(false);
            }
            else if (uri.Scheme == Uri.UriSchemeFile)
            {
                await CopyFromFileAsync(uri, destination, progress, token).ConfigureAwait(false);
            }
            else
            {
                throw new NotSupportedException(string.Format(Resources.UrlSchemeNotSupportedMessage, uri.Scheme));
            }
        }
        catch (Exception exception) when (exception is not WebException && !token.IsCancellationRequested)
        {
            // WebClient only threw WebException, and apps check for it to tell a failed download from other errors.
            throw ToWebException(exception);
        }
    }

    private async Task DownloadOverHttpAsync(Uri uri, Stream destination,
        IProgress<(long BytesReceived, long TotalBytes)> progress, HttpCompletionOption completionOption,
        CancellationToken token)
    {
        HttpClient client = GetHttpClient(authentication);

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);

        // These are the headers RequestCacheLevel.NoCacheNoStore sent, so that proxies don't return an old copy.
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true, NoStore = true };
        request.Headers.Pragma.Add(new NameValueHeaderValue("no-cache"));

        if (!string.IsNullOrEmpty(AutoUpdater.HttpUserAgent))
        {
            request.Headers.TryAddWithoutValidation("User-Agent", AutoUpdater.HttpUserAgent);
        }

        authentication?.ApplyToRequest(request);

        // HttpClient waits for the headers forever, while WebClient on .NET Core gave up after 100 seconds. HttpClient
        // stops watching this token when SendAsync returns, so a long download keeps only the read limit in CopyAsync.
        using var headersTimeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        headersTimeout.CancelAfter(TimeSpan.FromSeconds(100));

        using HttpResponseMessage response = await client
            .SendAsync(request, completionOption, headersTimeout.Token)
            .ConfigureAwait(false);

        // WebClient reported HTTP errors with this status and message, and apps may check the status.
        if (!response.IsSuccessStatusCode)
        {
            throw new WebException(
                string.Format(Resources.ServerErrorMessage, (int) response.StatusCode, response.ReasonPhrase),
                null, WebExceptionStatus.ProtocolError, null);
        }

        ResponseUri = response.RequestMessage?.RequestUri ?? uri;
        ContentDisposition =
            response.Content.Headers.TryGetValues("Content-Disposition", out IEnumerable<string> values)
                ? values.FirstOrDefault()
                : null;
        Encoding = GetEncoding(response.Content.Headers.ContentType?.CharSet);

        using Stream source = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
        await CopyAsync(source, destination, response.Content.Headers.ContentLength ?? -1, progress, token)
            .ConfigureAwait(false);
    }

    private static HttpClient GetHttpClient(IAuthentication authentication)
    {
        object key = authentication ?? NoAuthentication;

        // GetValue could create two clients when two threads ask at once, but ApplyToHandler must only run once.
        lock (HttpClients)
        {
            if (HttpClients.TryGetValue(key, out HttpClient client))
            {
                return client;
            }

            client = CreateHttpClient(authentication);
            HttpClients.Add(key, client);
            return client;
        }
    }

    private static HttpClient CreateHttpClient(IAuthentication authentication)
    {
        var handler = new HttpClientHandler();

        // WebClient used WebRequest.DefaultWebProxy, where null means no proxy, but .NET Core's HttpClient ignores it.
        // The proxy is only read here, so later changes to it don't reach this client.
        IWebProxy proxy = AutoUpdater.Proxy ?? WebRequest.DefaultWebProxy;
        if (proxy == null)
        {
            handler.UseProxy = false;
        }
        else
        {
            handler.Proxy = proxy;
        }

#if !NETFRAMEWORK
        // Windows 7 only enables TLS 1.0 by default, and .NET Core's HttpClient ignores ServicePointManager.
        if (Environment.OSVersion.Version < new Version(6, 2))
        {
            handler.SslProtocols = (SslProtocols) 192 | (SslProtocols) 768 | SslProtocols.Tls12;
        }
#endif

        // On .NET Framework, setting this would bypass ServicePointManager's callback.
        // It's only set when the app gives a callback, and like the proxy, the callback is only read here.
        Func<Uri, X509Certificate2, X509Chain, SslPolicyErrors, bool> validate =
            AutoUpdater.ServerCertificateValidationCallback;
        if (validate != null)
        {
            handler.ServerCertificateCustomValidationCallback = (request, certificate, chain, errors) =>
                validate(request.RequestUri, certificate, chain, errors);
        }

        authentication?.ApplyToHandler(handler);

        // A proxy that scans an update can hold back the headers for minutes, so only DownloadData limits that wait.
        return new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
    }

    private static async Task DownloadOverFtpAsync(Uri uri, Stream destination,
        IProgress<(long BytesReceived, long TotalBytes)> progress, CancellationToken token)
    {
        NetworkCredential credentials = GetFtpCredentials(uri);

        // ftps:// starts TLS as soon as it connects, while ftpes:// connects in plain text and then asks for TLS.
        FtpEncryptionMode encryptionMode = uri.Scheme switch
        {
            "ftps" => FtpEncryptionMode.Implicit,
            "ftpes" => FtpEncryptionMode.Explicit,
            _ => FtpEncryptionMode.None
        };

        // System.Uri doesn't know the ftps and ftpes schemes, so it gives no port when the URL leaves it out.
        int port = uri.Port > 0 ? uri.Port : encryptionMode == FtpEncryptionMode.Implicit ? 990 : 21;

        // These match FtpWebRequest, which waited 100 seconds for replies and 5 minutes for data.
        // Connecting to the server keeps FluentFTP's 15-second limit.
        var config = new FtpConfig
        {
            EncryptionMode = encryptionMode,
            ReadTimeout = 100000,
            DataConnectionConnectTimeout = 100000,
            DataConnectionReadTimeout = 300000
        };

        await using AsyncFtpClient client = credentials == null
            ? new AsyncFtpClient(uri.Host, port, config)
            : new AsyncFtpClient(uri.Host, credentials, port, config);

        // Without a handler, FluentFTP accepts only a certificate without errors. A data connection that presents the
        // control connection's certificate is accepted without asking again.
        Func<Uri, X509Certificate2, X509Chain, SslPolicyErrors, bool> validate =
            AutoUpdater.ServerCertificateValidationCallback;
        if (validate != null)
        {
            client.ValidateCertificate += (_, e) =>
            {
                // The copy keeps the app from disposing the certificate that FluentFTP still reads after this handler.
                using X509Certificate2 certificate = e.Certificate == null ? null : new X509Certificate2(e.Certificate);
                e.Accept = validate(uri, certificate, e.Chain, e.PolicyErrors);
            };
        }

        try
        {
            await client.Connect(token).ConfigureAwait(false);
        }
        catch (IOException)
        {
            // FluentFTP reports a host that DNS can't find the same way as a refused connection.
            // Looking the host up again throws the SocketException that tells the two apart.
            await Dns.GetHostAddressesAsync(uri.IdnHost).ConfigureAwait(false);
            throw;
        }

        // FtpWebRequest read the path relative to the login folder, unless it started with %2f to make it absolute.
        string path = Uri.UnescapeDataString(uri.AbsolutePath.Substring(1));

        long totalBytes = await client.GetFileSize(path, -1, token).ConfigureAwait(false);
        FtpProgressForwarder ftpProgress = progress == null ? null : new FtpProgressForwarder(progress, totalBytes);

        if (await client.DownloadStream(destination, path, 0, ftpProgress, token).ConfigureAwait(false))
        {
            return;
        }

        throw new WebException(string.Format(Resources.FtpFileNotSentMessage, path));
    }

    private static NetworkCredential GetFtpCredentials(Uri uri)
    {
        NetworkCredential credentials = AutoUpdater.FtpCredentials;

        if (credentials == null && uri.UserInfo.Length > 0)
        {
            string[] userInfo = uri.UserInfo.Split([':'], 2);
            credentials = new NetworkCredential(Uri.UnescapeDataString(userInfo[0]),
                userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty);
        }

        // Without a username, FluentFTP logs in anonymously, as FtpWebRequest did.
        if (string.IsNullOrEmpty(credentials?.UserName))
        {
            return null;
        }

        // FtpWebRequest logged in as domain\user, but FluentFTP would send the domain as a separate account.
        return string.IsNullOrEmpty(credentials.Domain)
            ? credentials
            : new NetworkCredential($@"{credentials.Domain}\{credentials.UserName}", credentials.Password);
    }

    private static async Task CopyFromFileAsync(Uri uri, Stream destination,
        IProgress<(long BytesReceived, long TotalBytes)> progress, CancellationToken token)
    {
        using var source = new FileStream(uri.LocalPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, true);
        await CopyAsync(source, destination, source.Length, progress, token).ConfigureAwait(false);
    }

    private static async Task CopyAsync(Stream source, Stream destination, long totalBytes,
        IProgress<(long BytesReceived, long TotalBytes)> progress, CancellationToken token)
    {
        var buffer = new byte[81920];
        long bytesReceived = 0;

        // This task only ends when the user cancels or the read timeout below runs out.
        using var readTimeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        Task stopped = Task.Delay(Timeout.InfiniteTimeSpan, readTimeout.Token);

        while (true)
        {
            // WebClient gave up when a server sent no data for 5 minutes, but HttpClient waits for each read forever.
            readTimeout.CancelAfter(TimeSpan.FromMinutes(5));
            Task<int> read = source.ReadAsync(buffer, 0, buffer.Length, token);

            // .NET Framework doesn't stop a read that has started, so the copy stops waiting for it instead.
            if (await Task.WhenAny(read, stopped).ConfigureAwait(false) == stopped)
            {
                // The read fails when the caller disposes the source, and nothing else would observe its exception.
                _ = read.ContinueWith(task => task.Exception, TaskContinuationOptions.OnlyOnFaulted);
                token.ThrowIfCancellationRequested();
                throw new WebException(Resources.OperationTimedOutMessage, WebExceptionStatus.Timeout);
            }

            int bytesRead = await read.ConfigureAwait(false);
            if (bytesRead == 0)
            {
                return;
            }

            await destination.WriteAsync(buffer, 0, bytesRead, token).ConfigureAwait(false);
            bytesReceived += bytesRead;
            progress?.Report((bytesReceived, totalBytes));
        }
    }

    private static Encoding GetEncoding(string charSet)
    {
        if (string.IsNullOrEmpty(charSet))
        {
            return null;
        }

        try
        {
            return Encoding.GetEncoding(charSet.Trim('"'));
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static WebException ToWebException(Exception exception)
    {
        // The caller didn't cancel the download, so the server took too long to send the headers.
        if (exception is OperationCanceledException)
        {
            return new WebException(Resources.OperationTimedOutMessage, exception, WebExceptionStatus.Timeout, null);
        }

        // .NET Framework's HttpClient wraps the WebException that says what went wrong in an HttpRequestException.
        if (exception.InnerException is WebException webException)
        {
            return new WebException(webException.Message, exception, webException.Status, null);
        }

        // .NET Core's WebClient reported a failed DNS lookup with this status.
        // Apps may check for it to tell that the computer is offline.
        SocketException socketException = exception as SocketException ?? exception.InnerException as SocketException;
        if (socketException is { SocketErrorCode: SocketError.HostNotFound or SocketError.NoData })
        {
            return new WebException(exception.Message, exception, WebExceptionStatus.NameResolutionFailure, null);
        }

        return new WebException(exception.Message, exception);
    }

    // FluentFTP reports progress from its download loop, and Progress<T> would post the reports out of order.
    private sealed class FtpProgressForwarder(
        IProgress<(long BytesReceived, long TotalBytes)> progress,
        long totalBytes)
        : IProgress<FtpProgress>
    {
        public void Report(FtpProgress value)
        {
            progress.Report((value.TransferredBytes, totalBytes));
        }
    }
}