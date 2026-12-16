using System.Xml.Serialization;

namespace AutoUpdaterDotNET;

/// <summary>
///     Enum representing the effect of the Mandatory flag.
/// </summary>
public enum Mode
{
    /// <summary>
    ///     In this mode, it ignores Remind Later and Skip values set previously and hide both buttons.
    /// </summary>
    [XmlEnum("0")] Normal,

    /// <summary>
    ///     In this mode, it won't show the close button in addition to Normal mode behavior.
    /// </summary>
    [XmlEnum("1")] Forced,

    /// <summary>
    ///     In this mode, it will start downloading and applying update without showing the standard update dialog in addition
    ///     to Forced mode behavior.
    /// </summary>
    [XmlEnum("2")] ForcedDownload
}
