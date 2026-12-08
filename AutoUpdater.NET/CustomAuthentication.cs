using System.Net.Http;

namespace AutoUpdaterDotNET;

/// <summary>
///     Provides a Custom Authentication header for web request.
/// </summary>
public class CustomAuthentication : IAuthentication
{
    /// <summary>
    ///     Initializes authorization header value for Custom Authentication
    /// </summary>
    /// <param name="httpRequestHeaderAuthorizationValue">Value to use as http request header authorization value</param>
    public CustomAuthentication(string httpRequestHeaderAuthorizationValue)
    {
        HttpRequestHeaderAuthorizationValue = httpRequestHeaderAuthorizationValue;
    }

    private string HttpRequestHeaderAuthorizationValue { get; }

    /// <inheritdoc />
    public void ApplyToHandler(HttpClientHandler handler)
    {
    }

    /// <inheritdoc />
    public void ApplyToRequest(HttpRequestMessage request)
    {
        // The value is sent as given, because the header's parser rejects some custom schemes.
        request.Headers.TryAddWithoutValidation("Authorization", ToString());
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return HttpRequestHeaderAuthorizationValue;
    }
}