using System;
using Xunit;

namespace AutoUpdaterDotNET.Tests;

public class UpdateCheckTests
{
    private const string DownloadUrl = "https://example.com/update.zip";
    private const string InstalledVersion = "1.0.0.0";
    private const string NewerVersion = "2.0.0.0";
    private const string NewestVersion = "3.0.0.0";

    private static UpdateInfoEventArgs CreateUpdateInfo(string version = NewerVersion)
    {
        return new UpdateInfoEventArgs { CurrentVersion = version, DownloadURL = DownloadUrl };
    }

    [Fact]
    public void Start_NewerVersion_ReportsUpdateAvailable()
    {
        using var settings = new AutoUpdaterSettings();
        AutoUpdater.InstalledVersion = new Version(InstalledVersion);

        UpdateInfoEventArgs report = settings.Check(CreateUpdateInfo());

        Assert.True(report.IsUpdateAvailable);
    }

    [Theory]
    [InlineData(InstalledVersion)]
    [InlineData("0.9.0.0")]
    public void Start_SameOrOlderVersion_ReportsNoUpdate(string version)
    {
        using var settings = new AutoUpdaterSettings();
        AutoUpdater.InstalledVersion = new Version(InstalledVersion);

        UpdateInfoEventArgs report = settings.Check(CreateUpdateInfo(version));

        Assert.False(report.IsUpdateAvailable);
    }

    [Fact]
    public void Start_InstalledVersionNotSet_UsesAssemblyVersion()
    {
        using var settings = new AutoUpdaterSettings();

        UpdateInfoEventArgs report = settings.Check(CreateUpdateInfo());

        Assert.Equal(typeof(UpdateCheckTests).Assembly.GetName().Version, report.InstalledVersion);
    }

    [Fact]
    public void Start_Asynchronous_ReportsUpdateFromBackgroundThread()
    {
        using var settings = new AutoUpdaterSettings();
        AutoUpdater.InstalledVersion = new Version(InstalledVersion);
        AutoUpdater.Synchronous = false;

        settings.Check(CreateUpdateInfo());
        UpdateInfoEventArgs report = settings.WaitForReport();

        Assert.True(report.IsUpdateAvailable);
    }

    [Fact]
    public void Start_AlreadyRunning_ReportsNothing()
    {
        using var settings = new AutoUpdaterSettings();
        AutoUpdater.Running = true;

        UpdateInfoEventArgs report = settings.Check(CreateUpdateInfo());

        Assert.Null(report);
    }

    [Theory]
    [InlineData(null, DownloadUrl)]
    [InlineData(NewerVersion, null)]
    public void Start_VersionOrUrlMissing_ReportsMissingFieldException(string version, string url)
    {
        using var settings = new AutoUpdaterSettings();
        var updateInfo = new UpdateInfoEventArgs { CurrentVersion = version, DownloadURL = url };

        UpdateInfoEventArgs report = settings.Check(updateInfo);

        Assert.IsType<MissingFieldException>(report.Error);
    }

    [Fact]
    public void Start_HandlerGivesNoUpdateInfo_ReportsMissingFieldException()
    {
        using var settings = new AutoUpdaterSettings();

        UpdateInfoEventArgs report = settings.Check((UpdateInfoEventArgs) null);

        Assert.IsType<MissingFieldException>(report.Error);
    }

    [Fact]
    public void Start_NoAppCastUrlAndNoHandler_ReportsError()
    {
        using var settings = new AutoUpdaterSettings();

        UpdateInfoEventArgs report = settings.Check((string) null);

        Assert.Contains(nameof(AutoUpdater.ParseUpdateInfoEvent), report.Error.Message);
    }

    [Fact]
    public void Start_PublicKeyWithoutAppCastUrl_ReportsInvalidOperationException()
    {
        using var settings = new AutoUpdaterSettings();
        using var key = new TestKey();
        AutoUpdater.PublicKey = key.PublicKey;

        UpdateInfoEventArgs report = settings.Check(CreateUpdateInfo());

        Assert.IsType<InvalidOperationException>(report.Error);
    }

    [Fact]
    public void Start_MandatoryUpdate_HidesRemindLaterAndSkipButtons()
    {
        using var settings = new AutoUpdaterSettings();
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        updateInfo.Mandatory.Value = true;

        settings.Check(updateInfo);

        Assert.True(AutoUpdater.Mandatory);
        Assert.False(AutoUpdater.ShowRemindLaterButton);
        Assert.False(AutoUpdater.ShowSkipButton);
    }

    [Fact]
    public void Start_MandatoryUpdateWithMode_UsesMode()
    {
        using var settings = new AutoUpdaterSettings();
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        updateInfo.Mandatory.Value = true;
        updateInfo.Mandatory.UpdateMode = Mode.ForcedDownload;

        settings.Check(updateInfo);

        Assert.Equal(Mode.ForcedDownload, AutoUpdater.UpdateMode);
    }

    [Theory]
    [InlineData("1.5.0.0", true)]
    [InlineData(InstalledVersion, false)]
    public void Start_MinimumVersion_MakesUpdateMandatoryOnlyBelowIt(string minimumVersion, bool expectedMandatory)
    {
        using var settings = new AutoUpdaterSettings();
        AutoUpdater.InstalledVersion = new Version(InstalledVersion);
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        updateInfo.Mandatory.Value = true;
        updateInfo.Mandatory.MinimumVersion = minimumVersion;

        settings.Check(updateInfo);

        Assert.Equal(expectedMandatory, AutoUpdater.Mandatory);
    }

    [Fact]
    public void Start_MandatorySetInCode_IgnoresAppCastMode()
    {
        using var settings = new AutoUpdaterSettings();
        AutoUpdater.Mandatory = true;
        AutoUpdater.UpdateMode = Mode.Forced;
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        updateInfo.Mandatory.UpdateMode = Mode.ForcedDownload;

        settings.Check(updateInfo);

        Assert.Equal(Mode.Forced, AutoUpdater.UpdateMode);
    }

    [Fact]
    public void Start_SkippedVersion_ReportsNothing()
    {
        using var settings = new AutoUpdaterSettings();
        settings.PersistenceProvider.SkippedVersion = new Version(NewerVersion);

        UpdateInfoEventArgs report = settings.Check(CreateUpdateInfo());

        Assert.Null(report);
    }

    [Fact]
    public void Start_NewerThanSkippedVersion_ForgetsSkippedVersion()
    {
        using var settings = new AutoUpdaterSettings();
        settings.PersistenceProvider.SkippedVersion = new Version(NewerVersion);

        settings.Check(CreateUpdateInfo(NewestVersion));

        Assert.Null(settings.PersistenceProvider.SkippedVersion);
    }

    [Fact]
    public void Start_MandatoryUpdate_IgnoresSkippedVersion()
    {
        using var settings = new AutoUpdaterSettings();
        settings.PersistenceProvider.SkippedVersion = new Version(NewerVersion);
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        updateInfo.Mandatory.Value = true;

        UpdateInfoEventArgs report = settings.Check(updateInfo);

        Assert.NotNull(report);
    }

    [Fact]
    public void Start_ReminderInFuture_ReportsNothing()
    {
        using var settings = new AutoUpdaterSettings();
        settings.PersistenceProvider.RemindLaterAt = DateTime.Now.AddDays(1);

        UpdateInfoEventArgs report = settings.Check(CreateUpdateInfo());

        Assert.Null(report);
    }

    [Fact]
    public void Start_ReminderInPast_ReportsUpdate()
    {
        using var settings = new AutoUpdaterSettings();
        settings.PersistenceProvider.RemindLaterAt = DateTime.Now.AddDays(-1);

        UpdateInfoEventArgs report = settings.Check(CreateUpdateInfo());

        Assert.NotNull(report);
    }

    [Fact]
    public void Start_MandatoryUpdate_IgnoresReminder()
    {
        using var settings = new AutoUpdaterSettings();
        settings.PersistenceProvider.RemindLaterAt = DateTime.Now.AddDays(1);
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        updateInfo.Mandatory.Value = true;

        UpdateInfoEventArgs report = settings.Check(updateInfo);

        Assert.NotNull(report);
    }

    [Fact]
    public void Start_NoPersistenceProvider_UsesRegistryProvider()
    {
        using var settings = new AutoUpdaterSettings();
        AutoUpdater.PersistenceProvider = null;
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        // A mandatory update skips the skipped-version and reminder reads, so the test never touches the registry.
        updateInfo.Mandatory.Value = true;

        settings.Check(updateInfo);

        Assert.IsType<RegistryPersistenceProvider>(AutoUpdater.PersistenceProvider);
    }

    [Fact]
    public void Start_NoAppTitle_TakesTitleFromAssembly()
    {
        using var settings = new AutoUpdaterSettings();

        settings.Check(CreateUpdateInfo());

        Assert.Equal(typeof(UpdateCheckTests).Assembly.GetName().Name, AutoUpdater.AppTitle);
    }
}