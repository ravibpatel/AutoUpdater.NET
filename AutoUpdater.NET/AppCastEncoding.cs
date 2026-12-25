using System.IO;
using System.Text;
using System.Xml;

namespace AutoUpdaterDotNET;

/// <summary>
///     Finds the encoding of an AppCast file. AppCastSigner compiles this file too, so it can tell when apps would read a
///     file in the wrong encoding.
/// </summary>
internal static class AppCastEncoding
{
    // Null when the AppCast isn't XML, or .NET can't read it in the encoding it declares.
    internal static Encoding Detect(byte[] data)
    {
        try
        {
            using var reader = new XmlTextReader(new MemoryStream(data));
            reader.XmlResolver = null;
            reader.Read();
            Encoding encoding = reader.Encoding;

            // Reading to the end throws when the file isn't saved in that encoding.
            while (reader.Read())
            {
            }

            return encoding;
        }
        catch (XmlException)
        {
            return null;
        }
    }
}