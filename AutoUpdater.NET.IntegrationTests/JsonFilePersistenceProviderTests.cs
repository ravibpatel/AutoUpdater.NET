using System;
using AutoUpdaterDotNET.IntegrationTests.Helpers;
using Xunit;

namespace AutoUpdaterDotNET.IntegrationTests;

public class JsonFilePersistenceProviderTests
{
    private const string FileName = "settings.json";
    private static readonly Version Version = new(2, 0, 0, 0);
    private static readonly DateTime RemindLaterAt = new(2030, 1, 2, 3, 4, 5);

    [Fact]
    public void GetSkippedVersion_SavedByOtherInstance_ReturnsIt()
    {
        using var folder = new TempFolder();
        string path = folder.GetPath(FileName);
        new JsonFilePersistenceProvider(path).SetSkippedVersion(Version);

        Version skippedVersion = new JsonFilePersistenceProvider(path).GetSkippedVersion();

        Assert.Equal(Version, skippedVersion);
    }

    [Fact]
    public void GetRemindLater_SavedByOtherInstance_ReturnsIt()
    {
        using var folder = new TempFolder();
        string path = folder.GetPath(FileName);
        new JsonFilePersistenceProvider(path).SetRemindLater(RemindLaterAt);

        DateTime? remindLaterAt = new JsonFilePersistenceProvider(path).GetRemindLater();

        Assert.Equal(RemindLaterAt, remindLaterAt);
    }

    [Fact]
    public void GetSkippedVersion_ClearedByOtherInstance_ReturnsNull()
    {
        using var folder = new TempFolder();
        string path = folder.GetPath(FileName);
        var provider = new JsonFilePersistenceProvider(path);
        provider.SetSkippedVersion(Version);
        provider.SetSkippedVersion(null);

        Version skippedVersion = new JsonFilePersistenceProvider(path).GetSkippedVersion();

        Assert.Null(skippedVersion);
    }

    [Fact]
    public void GetSkippedVersion_NoFile_ReturnsNull()
    {
        using var folder = new TempFolder();
        var provider = new JsonFilePersistenceProvider(folder.GetPath(FileName));

        Version skippedVersion = provider.GetSkippedVersion();

        Assert.Null(skippedVersion);
    }

    [Fact]
    public void GetRemindLater_NoFile_ReturnsNull()
    {
        using var folder = new TempFolder();
        var provider = new JsonFilePersistenceProvider(folder.GetPath(FileName));

        DateTime? remindLaterAt = provider.GetRemindLater();

        Assert.Null(remindLaterAt);
    }
}