using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AutoUpdaterDotNET.IntegrationTests.Helpers;

/// <summary>
///     An HTTP or HTTPS server on 127.0.0.1 that answers each request with the response a test gave for its target.
/// </summary>
internal sealed class FakeHttpServer : IDisposable
{
    private readonly X509Certificate2 _certificate;
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource _stopped = new();

    /// <summary>
    ///     Starts the server, which uses HTTPS when given a certificate.
    /// </summary>
    public FakeHttpServer(X509Certificate2 certificate = null)
    {
        _certificate = certificate;
        _listener.Start();
        _ = AcceptAsync();
    }

    /// <summary>
    ///     The whole response for each request target, such as "/update.xml". Other targets get 404 Not Found.
    /// </summary>
    public ConcurrentDictionary<string, byte[]> Responses { get; } = new();

    /// <summary>
    ///     If set, a request without this Authorization header gets 401 Unauthorized with a Basic challenge.
    /// </summary>
    public string RequiredAuthorization { get; set; }

    /// <summary>
    ///     If true, the server reads each request but never answers it.
    /// </summary>
    public bool HoldsConnections { get; set; }

    public ConcurrentQueue<ReceivedRequest> Requests { get; } = new();

    public void Dispose()
    {
        _stopped.Cancel();
        _listener.Stop();
    }

    public string GetUrl(string target)
    {
        string scheme = _certificate == null ? "http" : "https";
        return $"{scheme}://127.0.0.1:{((IPEndPoint) _listener.LocalEndpoint).Port}{target}";
    }

    public static byte[] Ok(string body, params string[] headers)
    {
        return Ok(Encoding.UTF8.GetBytes(body), headers);
    }

    public static byte[] Ok(byte[] body, params string[] headers)
    {
        return Response("200 OK", body, headers);
    }

    /// <summary>
    ///     Returns a response with the body's length, which closes the connection after it.
    /// </summary>
    public static byte[] Response(string status, byte[] body, params string[] headers)
    {
        var head = new StringBuilder($"HTTP/1.1 {status}\r\nContent-Length: {body.Length}\r\nConnection: close\r\n");
        foreach (string header in headers)
        {
            head.Append(header).Append("\r\n");
        }

        return [.. Encoding.ASCII.GetBytes(head.Append("\r\n").ToString()), .. body];
    }

    private async Task AcceptAsync()
    {
        while (true)
        {
            TcpClient client;
            try
            {
                client = await _listener.AcceptTcpClientAsync();
            }
            catch (Exception exception) when (exception is ObjectDisposedException or SocketException)
            {
                return;
            }

            _ = Task.Run(() => ServeAsync(client));
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        using (client)
        {
            try
            {
                Stream stream = client.GetStream();
                if (_certificate != null)
                {
                    var sslStream = new SslStream(stream);
                    await sslStream.AuthenticateAsServerAsync(_certificate);
                    stream = sslStream;
                }

                ReceivedRequest request = await ReadRequestAsync(stream);
                Requests.Enqueue(request);

                if (HoldsConnections)
                {
                    await Task.Delay(Timeout.Infinite, _stopped.Token);
                }

                byte[] response = GetResponse(request);
                await stream.WriteAsync(response, 0, response.Length, _stopped.Token);
            }
            catch (Exception exception) when (exception is IOException or AuthenticationException
                                                  or OperationCanceledException or ObjectDisposedException)
            {
                // The client gave up, or the test is over.
            }
        }
    }

    private byte[] GetResponse(ReceivedRequest request)
    {
        if (RequiredAuthorization != null &&
            (!request.Headers.TryGetValue("Authorization", out string authorization) ||
             authorization != RequiredAuthorization))
        {
            return Response("401 Unauthorized", [], "WWW-Authenticate: Basic realm=\"test\"");
        }

        return Responses.TryGetValue(request.Target, out byte[] response)
            ? response
            : Response("404 Not Found", []);
    }

    private static async Task<ReceivedRequest> ReadRequestAsync(Stream stream)
    {
        // A GET request has no body content, so it ends with the blank line after its headers.
        var head = new StringBuilder();
        var buffer = new byte[1];
        while (!head.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
        {
            if (await stream.ReadAsync(buffer, 0, 1) == 0)
            {
                throw new IOException("The client closed the connection before sending a request.");
            }

            head.Append((char) buffer[0]);
        }

        string[] lines = head.ToString().Split(["\r\n"], StringSplitOptions.RemoveEmptyEntries);
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (string line in lines.Skip(1))
        {
            int colon = line.IndexOf(':');
            headers[line.Substring(0, colon)] = line.Substring(colon + 1).Trim();
        }

        return new ReceivedRequest(lines[0].Split(' ')[1], headers);
    }
}

/// <summary>
///     A request that FakeHttpServer received.
/// </summary>
internal sealed class ReceivedRequest(string target, IReadOnlyDictionary<string, string> headers)
{
    /// <summary>
    ///     The request target, such as "/update.xml", or a full URL when the request came through a proxy.
    /// </summary>
    public string Target { get; } = target;

    public IReadOnlyDictionary<string, string> Headers { get; } = headers;
}