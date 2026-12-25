using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Xml;
using System.Xml.Serialization;
using AppCastSigner.Properties;
using AutoUpdaterDotNET;

namespace AppCastSigner;

/// <summary>
///     The update information of an AppCast XML file. It uses XmlSerializer and the element names of AutoUpdater.NET's
///     UpdateInfoEventArgs, so the tool reads files the same way the library does.
/// </summary>
[XmlRoot("item")]
public class AppCastFile
{
    private static readonly XmlSerializer Serializer = new(typeof(AppCastFile));

    [XmlElement("version")] public string CurrentVersion { get; set; }

    [XmlElement("url")] public string DownloadUrl { get; set; }

    [XmlElement("changelog")] public string ChangelogUrl { get; set; }

    [XmlElement("mandatory")] public Mandatory Mandatory { get; set; } = new();

    [XmlElement("executable")] public string ExecutablePath { get; set; }

    [XmlElement("args")] public string InstallerArgs { get; set; }

    [XmlElement("checksum")] public CheckSum CheckSum { get; set; }

    /// <summary>
    ///     Reads an AppCast file to edit, in the encoding that its XML declaration names.
    /// </summary>
    public static AppCastFile Load(string path)
    {
        // The signature line is removed first, as it isn't part of the update information.
        using var stream = new MemoryStream(KeyFile.RemoveSignature(File.ReadAllBytes(path)));
        using var reader = new XmlTextReader(stream);
        reader.XmlResolver = null;
        return Read(reader) ?? throw new XmlException(Messages.NotAppCastMessage);
    }

    /// <summary>
    ///     Reads a file the way AutoUpdater.NET reads a signed file. Returns null if the file isn't an AppCast file, and
    ///     sets isXml to false if it isn't XML at all.
    /// </summary>
    public static AppCastFile Parse(byte[] data, out bool isXml)
    {
        // AutoUpdater.NET reads signed files as UTF-8 and ignores the XML encoding declaration. It wouldn't find the
        // signature in a UTF-16 file, and would garble the non-ASCII text of a file in another encoding.
        try
        {
            _ = new UTF8Encoding(false, true).GetCharCount(data);
        }
        catch (DecoderFallbackException exception)
        {
            throw new InvalidDataException(Messages.NotUtf8Message, exception);
        }

        byte[] content = KeyFile.RemoveSignature(data);
        using var contentReader = new StreamReader(new MemoryStream(content), Encoding.UTF8);
        string text = contentReader.ReadToEnd();

        // Text that starts with "<" is meant to be XML, so a parse error is reported rather than taking it for JSON.
        isXml = text.TrimStart().StartsWith('<');
        if (isXml)
        {
            using var reader = new XmlTextReader(new StringReader(text));
            reader.XmlResolver = null;
            AppCastFile appCastFile = Read(reader);

            // Read past </item> too, so broken XML there is reported as such and not as a wrong encoding.
            while (reader.Read())
            {
            }

            // Apps without PublicKey use the byte order mark, then the declared encoding, then ANSI. The file has to be
            // read as UTF-8 there too, unless it's plain ASCII, which reads the same in any common encoding.
            bool readsAsUtf8 = content.AsSpan().StartsWith(Encoding.UTF8.Preamble) ||
                               Ascii.IsValid(content) ||
                               AppCastEncoding.Detect(content) is UTF8Encoding;

            return readsAsUtf8
                ? appCastFile
                : throw new InvalidDataException(Messages.WrongDeclaredEncodingMessage);
        }

        return null;
    }

    /// <summary>
    ///     Returns the AppCast file as UTF-8 XML, leaving out the elements and attributes whose values are null.
    /// </summary>
    public byte[] ToXml()
    {
        // The byte order mark makes apps without PublicKey read the file as UTF-8 even when the server sends no charset.
        var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(true), Indent = true };
        using var stream = new MemoryStream();
        using (var writer = XmlWriter.Create(stream, settings))
        {
            try
            {
                // Empty namespaces leave out the xmlns:xsi and xmlns:xsd attributes that XmlSerializer adds otherwise.
                Serializer.Serialize(writer, this, new XmlSerializerNamespaces([XmlQualifiedName.Empty]));
            }
            catch (InvalidOperationException exception) when (exception.InnerException is ArgumentException)
            {
                // XmlWriter rejects control characters, which a pasted value can contain. XmlSerializer wraps that
                // error, so it's thrown again as it was.
                throw new ArgumentException(exception.InnerException.Message, exception);
            }
        }

        return stream.ToArray();
    }

    /// <summary>
    ///     Throws InvalidDataException if apps can't use the update information.
    /// </summary>
    public void Validate()
    {
        if (!Version.TryParse(CurrentVersion, out _))
        {
            throw new InvalidDataException(Messages.InvalidFileVersionMessage);
        }

        if (!IsUrl(DownloadUrl))
        {
            throw new InvalidDataException(Messages.InvalidFileUrlMessage);
        }

        if (!string.IsNullOrWhiteSpace(ChangelogUrl) && !IsUrl(ChangelogUrl))
        {
            throw new InvalidDataException(Messages.InvalidFileChangelogUrlMessage);
        }

        // AutoUpdater.NET reads minVersion even when the update isn't required.
        string minimumVersion = Mandatory.MinimumVersion;
        if (!string.IsNullOrEmpty(minimumVersion) && !Version.TryParse(minimumVersion, out _))
        {
            throw new InvalidDataException(Messages.InvalidFileMinimumVersionMessage);
        }

        if (!IsInsideInstallationFolder(ExecutablePath))
        {
            throw new InvalidDataException(Messages.InvalidFileExecutableMessage);
        }

        if (HasChecksum())
        {
            string algorithm = CheckSum.GetAlgorithm();
            if (GetChecksumLength(algorithm) == null)
            {
                throw new InvalidDataException(Messages.ChecksumAlgorithmNotSupportedMessage);
            }

            if (!IsChecksum(CheckSum.Value, algorithm))
            {
                throw new InvalidDataException(string.Format(Messages.InvalidFileChecksumMessage, algorithm));
            }
        }
    }

    // AutoUpdater.NET treats an empty checksum as a missing one.
    public bool HasChecksum()
    {
        return !string.IsNullOrWhiteSpace(CheckSum?.Value);
    }

    // The mode only applies to a required update.
    public bool IsForcedDownload()
    {
        return Mandatory.Value && Mandatory.UpdateMode == Mode.ForcedDownload;
    }

    // Apps compare the checksum as text, so a checksum of the wrong length for its algorithm never matches.
    public static bool IsChecksum(string checksum, string algorithm)
    {
        string value = checksum.Trim();
        return value.Length == GetChecksumLength(algorithm) && value.All(Uri.IsHexDigit);
    }

    // Returns null for an algorithm that AutoUpdater.NET doesn't support.
    private static int? GetChecksumLength(string algorithm)
    {
        return algorithm switch
        {
            "MD5" => 32,
            "SHA1" => 40,
            "SHA256" => 64,
            "SHA384" => 96,
            "SHA512" => 128,
            _ => null
        };
    }

    // Matches how AutoUpdater.NET reads URLs: absolute, or relative to the AppCast file's URL.
    public static bool IsUrl(string text)
    {
        // The AppCast file's URL isn't known here, so one with a made-up scheme takes its place. With https, .NET would
        // accept a mistyped "https:/example.com" as a relative URL.
        return !string.IsNullOrWhiteSpace(text) && Uri.TryCreate(new Uri("appcast://example.com"), text.Trim(), out _);
    }

    // ZipExtractor only launches executables inside the installation folder, using the same check. It runs on
    // .NET Framework, which also rejects names with characters such as " or *.
    public static bool IsInsideInstallationFolder(string path)
    {
        // AutoUpdater.NET trims the path before using it.
        path = path?.Trim() ?? string.Empty;
        if (path.Length == 0)
        {
            return true;
        }

        if (Path.IsPathRooted(path) ||
            path.Split('\\', '/').Any(name => name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0))
        {
            return false;
        }

        string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(Path.Combine(root, path)).StartsWith(root, StringComparison.Ordinal);
    }

    // Returns null for XML with another root element, which only an app's own OnParseUpdateInfo handler can read.
    private static AppCastFile Read(XmlReader reader)
    {
        try
        {
            return Serializer.CanDeserialize(reader) ? (AppCastFile) Serializer.Deserialize(reader) : null;
        }
        catch (InvalidOperationException exception) when (exception.InnerException is XmlException xmlException)
        {
            // XmlSerializer wraps parse errors, whose own message says where the XML is broken.
            throw new XmlException(xmlException.Message, exception);
        }
        catch (InvalidOperationException exception)
        {
            // <mandatory> holds the only values that XmlSerializer converts, so the other errors are about it.
            throw new XmlException(Messages.InvalidMandatoryMessage, exception);
        }
    }
}

/// <summary>
///     The &lt;mandatory&gt; element of an AppCast file.
/// </summary>
public class Mandatory
{
    [XmlText] public bool Value { get; set; }

    // XmlSerializer leaves out a value equal to its default, so the mode is only written for 1 and 2.
    [XmlAttribute("mode")]
    [DefaultValue(Mode.Normal)]
    public Mode UpdateMode { get; set; }

    [XmlAttribute("minVersion")] public string MinimumVersion { get; set; }
}

/// <summary>
///     The update mode, written as a number as in AutoUpdater.NET.
/// </summary>
public enum Mode
{
    [XmlEnum("0")] Normal,
    [XmlEnum("1")] Forced,
    [XmlEnum("2")] ForcedDownload
}

/// <summary>
///     The &lt;checksum&gt; element of an AppCast file.
/// </summary>
public class CheckSum
{
    [XmlText] public string Value { get; set; }

    [XmlAttribute("algorithm")] public string HashingAlgorithm { get; set; }

    /// <summary>
    ///     Returns the algorithm that AutoUpdater.NET uses: the attribute's, or one picked from the checksum's length.
    /// </summary>
    public string GetAlgorithm()
    {
        return string.IsNullOrWhiteSpace(HashingAlgorithm)
            ? (Value?.Trim().Length ?? 0) switch
            {
                32 => "MD5",
                40 => "SHA1",
                96 => "SHA384",
                128 => "SHA512",
                _ => "SHA256"
            }
            : HashingAlgorithm.Trim().ToUpperInvariant();
    }
}