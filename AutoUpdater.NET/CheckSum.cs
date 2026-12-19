#nullable enable annotations

using System.Xml.Serialization;

namespace AutoUpdaterDotNET;

/// <summary>
///     Checksum class to fetch the XML values for checksum.
/// </summary>
public class CheckSum
{
    /// <summary>
    ///     Hash of the file.
    /// </summary>
    [XmlText]
    public string? Value { get; set; }

    /// <summary>
    ///     Hash algorithm that generated the hash. If it's empty, the length of the hash decides, and SHA256 is used
    ///     when the length doesn't match a supported algorithm.
    /// </summary>
    [XmlAttribute("algorithm")]
    public string? HashingAlgorithm { get; set; }
}