using System.Net.Http;

namespace AutoUpdaterDotNET;

/// <summary>
///     Interface for authentication
/// </summary>
public interface IAuthentication
{
    /// <summary>
    ///     Apply the authentication to the handler of the HTTP client that uses it. The client is reused, so this runs
    ///     only once, before the client sends its first request.
    /// </summary>
    /// <param name="handler">Handler to set up, for authentication that uses credentials.</param>
    void ApplyToHandler(HttpClientHandler handler);

    /// <summary>
    ///     Apply the authentication to an HTTP request before it is sent.
    /// </summary>
    /// <param name="request">Request to send, for authentication that uses headers.</param>
    void ApplyToRequest(HttpRequestMessage request);
}