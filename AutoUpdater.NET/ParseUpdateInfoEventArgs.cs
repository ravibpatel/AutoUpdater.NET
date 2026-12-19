using System;

namespace AutoUpdaterDotNET;

/// <summary>
///     An object of this class contains the AppCast file received from the server.
/// </summary>
public class ParseUpdateInfoEventArgs : EventArgs
{
    /// <summary>
    ///     An object containing the AppCast file received from the server.
    /// </summary>
    /// <param name="remoteData">A string containing remote data received from the AppCast file.</param>
    public ParseUpdateInfoEventArgs(string remoteData)
    {
        RemoteData = remoteData;
    }

    /// <summary>
    ///     Remote data received from the AppCast file, or null when Create got no AppCast URL.
    /// </summary>
    public string RemoteData { get; }

    /// <summary>
    ///     Set this object with values received from the AppCast file. Leaving it null, or leaving CurrentVersion or
    ///     DownloadURL empty, fails the check with a MissingFieldException.
    /// </summary>
    public UpdateInfoEventArgs UpdateInfo { get; set; }
}