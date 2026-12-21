using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Threading.Tasks;
using FluentFTP;

namespace AutoUpdaterDotNET.IntegrationTests.Helpers;

/// <summary>
///     An FTP server on 127.0.0.1 that serves files from memory, in plain text or over implicit or explicit TLS.
/// </summary>
internal sealed class FakeFtpServer : IDisposable
{
    public const string HomeFolder = "/home/user";

    private readonly FtpEncryptionMode _encryptionMode;
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);

    public FakeFtpServer(FtpEncryptionMode encryptionMode = FtpEncryptionMode.None)
    {
        _encryptionMode = encryptionMode;
        _listener.Start();
        _ = AcceptAsync();
    }

    /// <summary>
    ///     The login the server accepts, besides an anonymous one.
    /// </summary>
    public string UserName { get; set; } = "user";

    public string Password { get; set; } = "password";

    /// <summary>
    ///     The files by absolute path, such as "/home/user/update.zip". A relative path is read from HomeFolder.
    /// </summary>
    public ConcurrentDictionary<string, byte[]> Files { get; } = new();

    /// <summary>
    ///     If true, the server refuses AUTH TLS, as a server without TLS does.
    /// </summary>
    public bool RefusesTls { get; set; }

    /// <summary>
    ///     If true, the server doesn't support the SIZE command, so clients can't tell a file's size.
    /// </summary>
    public bool HidesSize { get; set; }

    /// <summary>
    ///     Every command the server received, in order.
    /// </summary>
    public ConcurrentQueue<string> Commands { get; } = new();

    public void Dispose()
    {
        _listener.Stop();
    }

    /// <summary>
    ///     Returns the URL of a path, using the scheme that matches the server's encryption mode.
    /// </summary>
    public string GetUrl(string path, string userInfo = null)
    {
        string scheme = _encryptionMode switch
        {
            FtpEncryptionMode.Implicit => "ftps",
            FtpEncryptionMode.Explicit => "ftpes",
            _ => "ftp"
        };
        string login = userInfo == null ? string.Empty : userInfo + "@";
        return $"{scheme}://{login}127.0.0.1:{((IPEndPoint) _listener.LocalEndpoint).Port}/{path}";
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
                await RunSessionAsync(client.GetStream());
            }
            catch (Exception exception) when (exception is IOException or AuthenticationException
                                                  or ObjectDisposedException or SocketException)
            {
                // The client gave up, or the test is over.
            }
        }
    }

    private async Task RunSessionAsync(Stream stream)
    {
        if (_encryptionMode == FtpEncryptionMode.Implicit)
        {
            stream = await StartTlsAsync(stream);
        }

        var reader = new StreamReader(stream, Encoding.UTF8);
        string userName = null;
        var protectsData = false;
        TcpListener dataListener = null;

        try
        {
            await ReplyAsync(stream, "220 Fake FTP server ready");

            while (await reader.ReadLineAsync() is { } line)
            {
                Commands.Enqueue(line);
                int space = line.IndexOf(' ');
                string command = (space < 0 ? line : line.Substring(0, space)).ToUpperInvariant();
                string argument = space < 0 ? string.Empty : line.Substring(space + 1);

                switch (command)
                {
                    case "AUTH" when _encryptionMode == FtpEncryptionMode.Explicit && !RefusesTls:
                        await ReplyAsync(stream, "234 Starting TLS");

                        // The client waits for the reply before the handshake, so the reader holds nothing yet.
                        stream = await StartTlsAsync(stream);
                        reader = new StreamReader(stream, Encoding.UTF8);
                        break;
                    case "USER":
                        userName = argument;
                        await ReplyAsync(stream, "331 Password required");
                        break;
                    case "PASS":
                        bool loggedIn = userName == "anonymous" || (userName == UserName && argument == Password);
                        await ReplyAsync(stream, loggedIn ? "230 Logged in" : "530 Login incorrect");
                        break;
                    case "PBSZ":
                        await ReplyAsync(stream, "200 PBSZ=0");
                        break;
                    case "PROT":
                        protectsData = argument == "P";
                        await ReplyAsync(stream, "200 Protection level set");
                        break;
                    case "FEAT":
                        await ReplyAsync(stream, HidesSize
                            ? "211-Features:\r\n UTF8\r\n211 End"
                            : "211-Features:\r\n SIZE\r\n UTF8\r\n211 End");
                        break;
                    case "OPTS":
                    case "TYPE":
                        await ReplyAsync(stream, "200 OK");
                        break;
                    case "SYST":
                        await ReplyAsync(stream, "215 UNIX Type: L8");
                        break;
                    case "PWD":
                        await ReplyAsync(stream, $"257 \"{HomeFolder}\" is the current directory");
                        break;
                    case "PASV":
                        dataListener?.Stop();
                        dataListener = new TcpListener(IPAddress.Loopback, 0);
                        dataListener.Start();
                        int port = ((IPEndPoint) dataListener.LocalEndpoint).Port;
                        await ReplyAsync(stream, $"227 Entering Passive Mode (127,0,0,1,{port / 256},{port % 256})");
                        break;
                    case "SIZE" when !HidesSize && Files.TryGetValue(GetFullPath(argument), out byte[] file):
                        await ReplyAsync(stream, $"213 {file.Length}");
                        break;
                    case "RETR" when dataListener != null && Files.TryGetValue(GetFullPath(argument), out byte[] file):
                        await ReplyAsync(stream, "150 Opening data connection");
                        await SendAsync(dataListener, file, protectsData);
                        await ReplyAsync(stream, "226 Transfer complete");
                        break;
                    case "SIZE":
                    case "RETR":
                        await ReplyAsync(stream, "550 File not found");
                        break;
                    case "QUIT":
                        await ReplyAsync(stream, "221 Goodbye");
                        return;
                    default:
                        await ReplyAsync(stream, $"502 {command} not implemented");
                        break;
                }
            }
        }
        finally
        {
            dataListener?.Stop();
        }
    }

    private static async Task SendAsync(TcpListener dataListener, byte[] file, bool protectsData)
    {
        using TcpClient client = await dataListener.AcceptTcpClientAsync();
        Stream stream = client.GetStream();
        if (protectsData)
        {
            stream = await StartTlsAsync(stream);
        }

        using (stream)
        {
            await stream.WriteAsync(file, 0, file.Length);
        }
    }

    private static async Task<Stream> StartTlsAsync(Stream stream)
    {
        var sslStream = new SslStream(stream);
        await sslStream.AuthenticateAsServerAsync(TestCertificate.Instance);
        return sslStream;
    }

    private static async Task ReplyAsync(Stream stream, string reply)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(reply + "\r\n");
        await stream.WriteAsync(bytes, 0, bytes.Length);
        await stream.FlushAsync();
    }

    private static string GetFullPath(string path)
    {
        return path.StartsWith("/", StringComparison.Ordinal) ? path : $"{HomeFolder}/{path}";
    }
}