using System;
using AutoUpdaterDotNET.IntegrationTests.Helpers;
using Xunit;

namespace AutoUpdaterDotNET.IntegrationTests;

public class RegistryStorageTests
{
    // The names RegistryStorage gives its registry values.
    private const string SkippedVersionValueName = "SkippedVersion";
    private const string RemindLaterValueName = "RemindLaterAt";

    private static readonly Version Version = new(2, 0, 0, 0);

    // The registry keeps the time to the second.
    private static readonly DateTime RemindLaterAt = new(2030, 1, 2, 3, 4, 5);

    [Fact]
    public void GetSkippedVersion_SavedByOtherInstance_ReturnsIt()
    {
        using var key = new TempRegistryKey();
        new RegistryStorage(key.Path).SetSkippedVersion(Version);

        Version skippedVersion = new RegistryStorage(key.Path).GetSkippedVersion();

        Assert.Equal(Version, skippedVersion);
    }

    [Fact]
    public void GetRemindLater_SavedByOtherInstance_ReturnsIt()
    {
        using var key = new TempRegistryKey();
        new RegistryStorage(key.Path).SetRemindLater(RemindLaterAt);

        DateTime? remindLaterAt = new RegistryStorage(key.Path).GetRemindLater();

        Assert.Equal(RemindLaterAt, remindLaterAt);
    }

    [Fact]
    public void GetSkippedVersion_ClearedByOtherInstance_ReturnsNull()
    {
        using var key = new TempRegistryKey();
        var storage = new RegistryStorage(key.Path);
        storage.SetSkippedVersion(Version);
        storage.SetSkippedVersion(null);

        Version skippedVersion = new RegistryStorage(key.Path).GetSkippedVersion();

        Assert.Null(skippedVersion);
    }

    [Fact]
    public void GetRemindLater_ClearedByOtherInstance_ReturnsNull()
    {
        using var key = new TempRegistryKey();
        var storage = new RegistryStorage(key.Path);
        storage.SetRemindLater(RemindLaterAt);
        storage.SetRemindLater(null);

        DateTime? remindLaterAt = new RegistryStorage(key.Path).GetRemindLater();

        Assert.Null(remindLaterAt);
    }

    [Fact]
    public void GetSkippedVersion_NoKey_ReturnsNull()
    {
        using var key = new TempRegistryKey();
        var storage = new RegistryStorage(key.Path);

        Version skippedVersion = storage.GetSkippedVersion();

        Assert.Null(skippedVersion);
    }

    [Fact]
    public void GetRemindLater_NoKey_ReturnsNull()
    {
        using var key = new TempRegistryKey();
        var storage = new RegistryStorage(key.Path);

        DateTime? remindLaterAt = storage.GetRemindLater();

        Assert.Null(remindLaterAt);
    }

    [Fact]
    public void GetSkippedVersion_UnreadableValue_ReturnsNull()
    {
        using var key = new TempRegistryKey();
        key.SetValue(SkippedVersionValueName, "two");
        var storage = new RegistryStorage(key.Path);

        Version skippedVersion = storage.GetSkippedVersion();

        Assert.Null(skippedVersion);
    }

    [Fact]
    public void GetRemindLater_UnreadableValue_ReturnsNull()
    {
        using var key = new TempRegistryKey();
        key.SetValue(RemindLaterValueName, "tomorrow");
        var storage = new RegistryStorage(key.Path);

        DateTime? remindLaterAt = storage.GetRemindLater();

        Assert.Null(remindLaterAt);
    }
}