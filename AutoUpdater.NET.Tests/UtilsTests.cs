using System.Collections.ObjectModel;
using System.Drawing;
using Xunit;

namespace AutoUpdaterDotNET.Tests;

public class UtilsTests
{
    [Theory]
    [InlineData(new[] { "--input", "update.zip" }, "--input update.zip")]
    [InlineData(new[] { @"C:\Program Files\App" }, "\"C:\\Program Files\\App\"")]
    [InlineData(new[] { @"C:\My App\" }, "\"C:\\My App\\\\\"")]
    [InlineData(new[] { @"C:\App\" }, @"C:\App\")]
    [InlineData(new[] { "say \"hi\"" }, "\"say \\\"hi\\\"\"")]
    [InlineData(new[] { "" }, "\"\"")]
    [InlineData(new string[0], "")]
    public void BuildArguments_Arguments_ReturnsThemQuotedWhereNeeded(string[] arguments, string expected)
    {
        string commandLine = Utils.BuildArguments(new Collection<string>(arguments));

        Assert.Equal(expected, commandLine);
    }

    [Fact]
    public void BuildArguments_Null_ReturnsEmptyString()
    {
        string commandLine = Utils.BuildArguments(null);

        Assert.Equal(string.Empty, commandLine);
    }

    [Fact]
    public void CreateIcon_Bitmap_ReturnsIconOfSameSize()
    {
        using var bitmap = new Bitmap(32, 32);

        using Icon icon = Utils.CreateIcon(bitmap);

        Assert.Equal(bitmap.Size, icon.Size);
    }

    [Theory]
    [InlineData(null, "AutoUpdater.NET")]
    [InlineData("", "AutoUpdater.NET")]
    [InlineData("MyApp", "MyApp")]
    public void GetUserAgent_HttpUserAgent_ReturnsItOrDefault(string httpUserAgent, string expected)
    {
        using var settings = new AutoUpdaterSettings();
        AutoUpdater.HttpUserAgent = httpUserAgent;

        string userAgent = AutoUpdater.GetUserAgent();

        Assert.Equal(expected, userAgent);
    }
}