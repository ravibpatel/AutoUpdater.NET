using System;
using Xunit;

namespace AutoUpdaterDotNET.Tests;

public class AutoUpdaterBuilderTests
{
    [Fact]
    public void AppTitle_NoCheck_TakesTitleFromEntryAssembly()
    {
        var settings = new AutoUpdaterBuilder();

        string appTitle = settings.AppTitle;

        Assert.Equal(typeof(AutoUpdaterBuilderTests).Assembly.GetName().Name, appTitle);
    }

    [Theory]
    [InlineData(null, "AutoUpdater.NET")]
    [InlineData("", "AutoUpdater.NET")]
    [InlineData("MyApp", "MyApp")]
    public void GetUserAgent_UserAgent_ReturnsItOrDefault(string configuredUserAgent, string expected)
    {
        AutoUpdaterBuilder settings = AutoUpdater.Create(null).WithUserAgent(configuredUserAgent);

        string userAgent = settings.GetUserAgent();

        Assert.Equal(expected, userAgent);
    }

    [Fact]
    public void WithRemindLater_IntervalPastMaxDate_ThrowsArgumentOutOfRangeException()
    {
        AutoUpdaterBuilder updater = AutoUpdater.Create(null);

        void WithRemindLater()
        {
            updater.WithRemindLater(TimeSpan.MaxValue);
        }

        Assert.Throws<ArgumentOutOfRangeException>(WithRemindLater);
    }
}