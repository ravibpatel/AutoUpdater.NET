#nullable enable annotations

using System;
using System.Xml.Serialization;

namespace AutoUpdaterDotNET;

/// <summary>
///     Object of this class gives you all the details about the update useful in handling the update logic yourself.
/// </summary>
[XmlRoot("item")]
public class UpdateInfoEventArgs : EventArgs
{
    /// <inheritdoc />
    public UpdateInfoEventArgs()
    {
        Mandatory = new Mandatory();
    }

    /// <summary>
    ///     If a new update is available, then returns true otherwise false.
    /// </summary>
    public bool IsUpdateAvailable { get; set; }

    /// <summary>
    ///     The error that stopped the check, or null when it succeeded. When it's set, the other properties aren't
    ///     filled in.
    /// </summary>
    [XmlIgnore]
    public Exception? Error { get; set; }

    /// <summary>
    ///     The download URL of the update file.
    /// </summary>
    [XmlElement("url")]
    public string DownloadURL
    {
        get => GetUrl(Settings?.BaseUri, field)!;
        set;
    }

    /// <summary>
    ///     URL of the webpage specifying changes in the new update.
    /// </summary>
    [XmlElement("changelog")]
    public string? ChangelogURL
    {
        get => GetUrl(Settings?.BaseUri, field);
        set;
    }

    /// <summary>
    ///     Returns the newest version of the application available to download.
    /// </summary>
    [XmlElement("version")]
    public string CurrentVersion { get; set; } = null!;

    /// <summary>
    ///     Returns the version of the application currently installed on the user's PC.
    /// </summary>
    public Version InstalledVersion { get; set; } = null!;

    /// <summary>
    ///     Shows if the update is required or optional.
    /// </summary>
    [XmlElement("mandatory")]
    public Mandatory Mandatory { get; set; }

    /// <summary>
    ///     Executable path of the updated application relative to the installation directory. Absolute paths and paths
    ///     outside the installation directory are not launched.
    /// </summary>
    [XmlElement("executable")]
    public string? ExecutablePath { get; set; }

    /// <summary>
    ///     Command line arguments used by Installer.
    /// </summary>
    [XmlElement("args")]
    public string? InstallerArgs { get; set; }

    /// <summary>
    ///     Checksum of the update file.
    /// </summary>
    [XmlElement("checksum")]
    public CheckSum? CheckSum { get; set; }

    /// <summary>
    ///     Settings of the check that found this update, or of the builder that showed it, which the dialogs use.
    /// </summary>
    internal AutoUpdaterBuilder? Settings { get; set; }

    internal static string? GetUrl(Uri? baseUri, string? url)
    {
        // An indented XML file can put the URL on its own line.
        url = url?.Trim();
        if (baseUri != null && !string.IsNullOrEmpty(url) && Uri.IsWellFormedUriString(url, UriKind.Relative))
        {
            var uri = new Uri(baseUri, url);

            if (uri.IsAbsoluteUri)
            {
                url = uri.AbsoluteUri;
            }
        }

        return url;
    }
}