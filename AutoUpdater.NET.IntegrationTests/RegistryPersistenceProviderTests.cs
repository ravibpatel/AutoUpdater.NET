using System;
using AutoUpdaterDotNET.IntegrationTests.Helpers;
using Xunit;

namespace AutoUpdaterDotNET.IntegrationTests;

public class RegistryPersistenceProviderTests
{
    // The names RegistryPersistenceProvider gives its registry values.
    private const string SkippedVersionValueName = "SkippedVersion";
    private const string RemindLaterValueName = "RemindLaterAt";

    private static readonly Version Version = new(2, 0, 0, 0);

    // The registry keeps the time to the second.
    private static readonly DateTime RemindLaterAt = new(2030, 1, 2, 3, 4, 5);

    [Fact]
    public void GetSkippedVersion_SavedByOtherInstance_ReturnsIt()
    {
        using var key = new TempRegistryKey();
        new RegistryPersistenceProvider(key.Path).SetSkippedVersion(Version);

        Version skippedVersion = new RegistryPersistenceProvider(key.Path).GetSkippedVersion();

        Assert.Equal(Version, skippedVersion);
    }

    [Fact]
    public void GetRemindLater_SavedByOtherInstance_ReturnsIt()
    {
        using var key = new TempRegistryKey();
        new RegistryPersistenceProvider(key.Path).SetRemindLater(RemindLaterAt);

        DateTime? remindLaterAt = new RegistryPersistenceProvider(key.Path).GetRemindLater();

        Assert.Equal(RemindLaterAt, remindLaterAt);
    }

    [Fact]
    public void GetSkippedVersion_ClearedByOtherInstance_ReturnsNull()
    {
        using var key = new TempRegistryKey();
        var provider = new RegistryPersistenceProvider(key.Path);
        provider.SetSkippedVersion(Version);
        provider.SetSkippedVersion(null);

        Version skippedVersion = new RegistryPersistenceProvider(key.Path).GetSkippedVersion();

        Assert.Null(skippedVersion);
    }

    [Fact]
    public void GetRemindLater_ClearedByOtherInstance_ReturnsNull()
    {
        using var key = new TempRegistryKey();
        var provider = new RegistryPersistenceProvider(key.Path);
        provider.SetRemindLater(RemindLaterAt);
        provider.SetRemindLater(null);

        DateTime? remindLaterAt = new RegistryPersistenceProvider(key.Path).GetRemindLater();

        Assert.Null(remindLaterAt);
    }

    [Fact]
    public void GetSkippedVersion_NoKey_ReturnsNull()
    {
        using var key = new TempRegistryKey();
        var provider = new RegistryPersistenceProvider(key.Path);

        Version skippedVersion = provider.GetSkippedVersion();

        Assert.Null(skippedVersion);
    }

    [Fact]
    public void GetRemindLater_NoKey_ReturnsNull()
    {
        using var key = new TempRegistryKey();
        var provider = new RegistryPersistenceProvider(key.Path);

        DateTime? remindLaterAt = provider.GetRemindLater();

        Assert.Null(remindLaterAt);
    }

    [Fact]
    public void GetSkippedVersion_UnreadableValue_ReturnsNull()
    {
        using var key = new TempRegistryKey();
        key.SetValue(SkippedVersionValueName, "two");
        var provider = new RegistryPersistenceProvider(key.Path);

        Version skippedVersion = provider.GetSkippedVersion();

        Assert.Null(skippedVersion);
    }

    [Fact]
    public void GetRemindLater_UnreadableValue_ReturnsNull()
    {
        using var key = new TempRegistryKey();
        key.SetValue(RemindLaterValueName, "tomorrow");
        var provider = new RegistryPersistenceProvider(key.Path);

        DateTime? remindLaterAt = provider.GetRemindLater();

        Assert.Null(remindLaterAt);
    }
}