using System;
using AutoUpdaterDotNET.IntegrationTests.Helpers;
using Xunit;

namespace AutoUpdaterDotNET.IntegrationTests;

public class JsonFileStorageTests
{
    private const string FileName = "settings.json";
    private static readonly Version Version = new(2, 0, 0, 0);
    private static readonly DateTime RemindLaterAt = new(2030, 1, 2, 3, 4, 5);

    [Fact]
    public void GetSkippedVersion_SavedByOtherInstance_ReturnsIt()
    {
        using var folder = new TempFolder();
        string path = folder.GetPath(FileName);
        new JsonFileStorage(path).SetSkippedVersion(Version);

        Version skippedVersion = new JsonFileStorage(path).GetSkippedVersion();

        Assert.Equal(Version, skippedVersion);
    }

    [Fact]
    public void GetRemindLater_SavedByOtherInstance_ReturnsIt()
    {
        using var folder = new TempFolder();
        string path = folder.GetPath(FileName);
        new JsonFileStorage(path).SetRemindLater(RemindLaterAt);

        DateTime? remindLaterAt = new JsonFileStorage(path).GetRemindLater();

        Assert.Equal(RemindLaterAt, remindLaterAt);
    }

    [Fact]
    public void GetSkippedVersion_ClearedByOtherInstance_ReturnsNull()
    {
        using var folder = new TempFolder();
        string path = folder.GetPath(FileName);
        var storage = new JsonFileStorage(path);
        storage.SetSkippedVersion(Version);
        storage.SetSkippedVersion(null);

        Version skippedVersion = new JsonFileStorage(path).GetSkippedVersion();

        Assert.Null(skippedVersion);
    }

    [Fact]
    public void GetSkippedVersion_NoFile_ReturnsNull()
    {
        using var folder = new TempFolder();
        var storage = new JsonFileStorage(folder.GetPath(FileName));

        Version skippedVersion = storage.GetSkippedVersion();

        Assert.Null(skippedVersion);
    }

    [Fact]
    public void GetRemindLater_NoFile_ReturnsNull()
    {
        using var folder = new TempFolder();
        var storage = new JsonFileStorage(folder.GetPath(FileName));

        DateTime? remindLaterAt = storage.GetRemindLater();

        Assert.Null(remindLaterAt);
    }
}