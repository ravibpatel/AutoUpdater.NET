using System.Text;
using Xunit;

namespace AutoUpdaterDotNET.Tests;

public class AppCastEncodingTests
{
    [Theory]
    [InlineData("utf-8")]
    [InlineData("iso-8859-1")]
    public void Detect_XmlDeclaration_ReturnsItsEncoding(string name)
    {
        byte[] data = Encoding.ASCII.GetBytes($"<?xml version=\"1.0\" encoding=\"{name}\"?><item />");

        Encoding encoding = AppCastEncoding.Detect(data);

        Assert.Equal(name, encoding.WebName);
    }

    [Theory]
    [InlineData("<item />")]
    [InlineData("<?xml version=\"1.0\"?><item />")]
    public void Detect_NoDeclaredEncoding_ReturnsUtf8(string appCast)
    {
        Encoding encoding = AppCastEncoding.Detect(Encoding.ASCII.GetBytes(appCast));

        Assert.Equal(Encoding.UTF8.WebName, encoding.WebName);
    }

    [Fact]
    public void Detect_AnsiFileDeclaringUtf8_ReturnsNull()
    {
        byte[] data = Encoding.GetEncoding("iso-8859-1")
            .GetBytes("<?xml version=\"1.0\" encoding=\"utf-8\"?><item><args>é</args></item>");

        Encoding encoding = AppCastEncoding.Detect(data);

        Assert.Null(encoding);
    }

    // XmlSerializer writes a utf-16 declaration to a string, which apps then often save as UTF-8.
    [Theory]
    [InlineData("<?xml version=\"1.0\" encoding=\"unknown\"?><item />")]
    [InlineData("<?xml version=\"1.0\" encoding=\"utf-16\"?><item />")]
    [InlineData("<?xml version=\"1.0\" encoding=\"unicode\"?><item />")]
    [InlineData("{ \"version\": \"2.0.0.0\" }")]
    public void Detect_NoUsableEncoding_ReturnsNull(string appCast)
    {
        Encoding encoding = AppCastEncoding.Detect(Encoding.ASCII.GetBytes(appCast));

        Assert.Null(encoding);
    }
}