using System;
using System.Threading.Tasks;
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
        settings.Builder.WithInstalledVersion(new Version(InstalledVersion));

        UpdateInfoEventArgs report = settings.Check(CreateUpdateInfo());

        Assert.True(report.IsUpdateAvailable);
    }

    [Theory]
    [InlineData(InstalledVersion)]
    [InlineData("0.9.0.0")]
    public void Start_SameOrOlderVersion_ReportsNoUpdate(string version)
    {
        using var settings = new AutoUpdaterSettings();
        settings.Builder.WithInstalledVersion(new Version(InstalledVersion));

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
    public void Start_HandlerThrows_ThrowsToCaller()
    {
        using var settings = new AutoUpdaterSettings();
        settings.Builder.OnCheckForUpdate(_ => throw new InvalidOperationException());

        void Check()
        {
            settings.Check(CreateUpdateInfo());
        }

        Assert.Throws<InvalidOperationException>(Check);
    }

    [Fact]
    public void Start_AlreadyRunning_ReportsNothing()
    {
        using var settings = new AutoUpdaterSettings();
        AutoUpdaterBuilder.Running = true;

        UpdateInfoEventArgs report = settings.Check(CreateUpdateInfo());

        Assert.Null(report);
    }

    [Fact]
    public async Task StartAsync_NewerVersion_ReportsBeforeCompleting()
    {
        using var settings = new AutoUpdaterSettings();
        settings.Builder.WithInstalledVersion(new Version(InstalledVersion));

        UpdateInfoEventArgs report = await settings.CheckAsync(CreateUpdateInfo());

        Assert.True(report.IsUpdateAvailable);
    }

    [Fact]
    public async Task StartAsync_AlreadyRunning_CompletesWithoutReport()
    {
        using var settings = new AutoUpdaterSettings();
        AutoUpdaterBuilder.Running = true;

        UpdateInfoEventArgs report = await settings.CheckAsync(CreateUpdateInfo());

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

        Assert.Contains(nameof(AutoUpdaterBuilder.OnParseUpdateInfo), report.Error!.Message);
    }

    [Fact]
    public void Start_PublicKeyWithoutAppCastUrl_ReportsInvalidOperationException()
    {
        using var settings = new AutoUpdaterSettings();
        using var key = new TestKey();
        settings.Builder.WithPublicKey(key.PublicKey);

        UpdateInfoEventArgs report = settings.Check(CreateUpdateInfo());

        Assert.IsType<InvalidOperationException>(report.Error);
    }

    [Fact]
    public void Start_MandatoryUpdate_HidesRemindLaterAndSkipButtons()
    {
        using var settings = new AutoUpdaterSettings();
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        updateInfo.Mandatory.Value = true;

        UpdateInfoEventArgs report = settings.Check(updateInfo);

        Assert.NotNull(report.Settings!.Mandatory);
        Assert.False(report.Settings.ShowRemindLaterButton);
        Assert.False(report.Settings.ShowSkipButton);
    }

    [Fact]
    public void Start_MandatoryUpdateWithMode_UsesMode()
    {
        using var settings = new AutoUpdaterSettings();
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        updateInfo.Mandatory.Value = true;
        updateInfo.Mandatory.UpdateMode = Mode.ForcedDownload;

        UpdateInfoEventArgs report = settings.Check(updateInfo);

        Assert.Equal(Mode.ForcedDownload, report.Settings!.Mandatory);
    }

    [Theory]
    [InlineData("1.5.0.0", Mode.Normal)]
    [InlineData(InstalledVersion, null)]
    public void Start_MinimumVersion_MakesUpdateMandatoryOnlyBelowIt(string minimumVersion, Mode? expectedMandatory)
    {
        using var settings = new AutoUpdaterSettings();
        settings.Builder.WithInstalledVersion(new Version(InstalledVersion));
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        updateInfo.Mandatory.Value = true;
        updateInfo.Mandatory.MinimumVersion = minimumVersion;

        UpdateInfoEventArgs report = settings.Check(updateInfo);

        Assert.Equal(expectedMandatory, report.Settings!.Mandatory);
    }

    [Fact]
    public void Start_MandatorySetInCode_IgnoresAppCastMode()
    {
        using var settings = new AutoUpdaterSettings();
        settings.Builder.AsMandatory(Mode.Forced);
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        updateInfo.Mandatory.UpdateMode = Mode.ForcedDownload;

        UpdateInfoEventArgs report = settings.Check(updateInfo);

        Assert.Equal(Mode.Forced, report.Settings!.Mandatory);
    }

    [Fact]
    public void Start_SkippedVersion_ReportsNothing()
    {
        using var settings = new AutoUpdaterSettings();
        settings.Storage.SkippedVersion = new Version(NewerVersion);

        UpdateInfoEventArgs report = settings.Check(CreateUpdateInfo());

        Assert.Null(report);
    }

    [Fact]
    public void Start_NewerThanSkippedVersion_ForgetsSkippedVersion()
    {
        using var settings = new AutoUpdaterSettings();
        settings.Storage.SkippedVersion = new Version(NewerVersion);

        settings.Check(CreateUpdateInfo(NewestVersion));

        Assert.Null(settings.Storage.SkippedVersion);
    }

    [Fact]
    public void Start_MandatoryUpdate_IgnoresSkippedVersion()
    {
        using var settings = new AutoUpdaterSettings();
        settings.Storage.SkippedVersion = new Version(NewerVersion);
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        updateInfo.Mandatory.Value = true;

        UpdateInfoEventArgs report = settings.Check(updateInfo);

        Assert.NotNull(report);
    }

    [Fact]
    public void Start_ReminderInFuture_ReportsNothing()
    {
        using var settings = new AutoUpdaterSettings();
        settings.Storage.RemindLaterAt = DateTime.Now.AddDays(1);

        UpdateInfoEventArgs report = settings.Check(CreateUpdateInfo());

        Assert.Null(report);
    }

    [Fact]
    public void Start_ReminderInPast_ReportsUpdate()
    {
        using var settings = new AutoUpdaterSettings();
        settings.Storage.RemindLaterAt = DateTime.Now.AddDays(-1);

        UpdateInfoEventArgs report = settings.Check(CreateUpdateInfo());

        Assert.NotNull(report);
    }

    [Fact]
    public void Start_MandatoryUpdate_IgnoresReminder()
    {
        using var settings = new AutoUpdaterSettings();
        settings.Storage.RemindLaterAt = DateTime.Now.AddDays(1);
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        updateInfo.Mandatory.Value = true;

        UpdateInfoEventArgs report = settings.Check(updateInfo);

        Assert.NotNull(report);
    }

    [Fact]
    public void Start_NoStorage_UsesRegistryStorage()
    {
        using var settings = new AutoUpdaterSettings();
        settings.Builder.WithStorage(null);
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        // A mandatory update skips the skipped-version and reminder reads, so the test never touches the registry.
        updateInfo.Mandatory.Value = true;

        UpdateInfoEventArgs report = settings.Check(updateInfo);

        Assert.IsType<RegistryStorage>(report.Settings!.Storage);
    }

    [Fact]
    public void Start_NoAppTitle_TakesTitleFromAssembly()
    {
        using var settings = new AutoUpdaterSettings();

        UpdateInfoEventArgs report = settings.Check(CreateUpdateInfo());

        Assert.Equal(typeof(UpdateCheckTests).Assembly.GetName().Name, report.Settings!.AppTitle);
    }

    [Fact]
    public void Start_MandatoryUpdate_LeavesBuilderOptional()
    {
        using var settings = new AutoUpdaterSettings();
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        updateInfo.Mandatory.Value = true;

        settings.Check(updateInfo);

        Assert.Null(settings.Builder.Mandatory);
        Assert.True(settings.Builder.ShowSkipButton);
    }

    [Fact]
    public void Start_ObsoleteFields_ChecksWithThem()
    {
        using var settings = new AutoUpdaterSettings();
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        // A mandatory update skips the skipped-version and reminder reads, so the test never touches the registry.
        updateInfo.Mandatory.Value = true;
        UpdateInfoEventArgs report = null;
#pragma warning disable CS0618 // The obsolete fields must keep working until they're removed.
        AutoUpdater.Synchronous = true;
        AutoUpdater.InstalledVersion = new Version(NewestVersion);
        AutoUpdater.ParseUpdateInfoEvent += args => args.UpdateInfo = updateInfo;
        AutoUpdater.CheckForUpdateEvent += args => report = args;

        AutoUpdater.Start(null, typeof(UpdateCheckTests).Assembly);
#pragma warning restore CS0618

        Assert.False(report.IsUpdateAvailable);
    }

    [Fact]
    public void Start_ObsoleteSynchronousHandlerThrows_ThrowsToCaller()
    {
        using var settings = new AutoUpdaterSettings();
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        // A mandatory update skips the skipped-version and reminder reads, so the test never touches the registry.
        updateInfo.Mandatory.Value = true;
#pragma warning disable CS0618 // The obsolete fields must keep working until they're removed.
        AutoUpdater.Synchronous = true;
        AutoUpdater.ParseUpdateInfoEvent += args => args.UpdateInfo = updateInfo;
        AutoUpdater.CheckForUpdateEvent += _ => throw new InvalidOperationException();

        void Start()
        {
            AutoUpdater.Start(null, typeof(UpdateCheckTests).Assembly);
        }
#pragma warning restore CS0618

        Assert.Throws<InvalidOperationException>(Start);
    }

    [Fact]
    public void Start_ObsoleteAsynchronous_ReportsUpdateFromBackgroundThread()
    {
        using var settings = new AutoUpdaterSettings();
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        // A mandatory update skips the skipped-version and reminder reads, so the test never touches the registry.
        updateInfo.Mandatory.Value = true;
#pragma warning disable CS0618 // The obsolete fields must keep working until they're removed.
        AutoUpdater.InstalledVersion = new Version(InstalledVersion);
        AutoUpdater.ParseUpdateInfoEvent += args => args.UpdateInfo = updateInfo;
        AutoUpdater.CheckForUpdateEvent += settings.Report;

        AutoUpdater.Start(null, typeof(UpdateCheckTests).Assembly);
#pragma warning restore CS0618
        UpdateInfoEventArgs report = settings.WaitForReport();

        Assert.True(report.IsUpdateAvailable);
    }

#pragma warning disable CS0618 // The obsolete fields and their enum must keep working until they're removed.
    [Theory]
    [InlineData(30, RemindLaterFormat.Minutes, 30)]
    [InlineData(12, RemindLaterFormat.Hours, 720)]
    [InlineData(2, RemindLaterFormat.Days, 2880)]
    public void Start_ObsoleteRemindLaterFields_ConvertsThemToInterval(
        int remindLaterAt,
        RemindLaterFormat remindLaterTimeSpan,
        int expectedMinutes
    )
    {
        using var settings = new AutoUpdaterSettings();
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        // A mandatory update skips the skipped-version and reminder reads, so the test never touches the registry.
        updateInfo.Mandatory.Value = true;
        UpdateInfoEventArgs report = null;
        AutoUpdater.Synchronous = true;
        AutoUpdater.LetUserSelectRemindLater = false;
        AutoUpdater.RemindLaterAt = remindLaterAt;
        AutoUpdater.RemindLaterTimeSpan = remindLaterTimeSpan;
        AutoUpdater.ParseUpdateInfoEvent += args => args.UpdateInfo = updateInfo;
        AutoUpdater.CheckForUpdateEvent += args => report = args;

        AutoUpdater.Start(null, typeof(UpdateCheckTests).Assembly);

        Assert.Equal(TimeSpan.FromMinutes(expectedMinutes), report.Settings!.ReminderAfter);
    }

    [Fact]
    public void Start_ObsoleteLetUserSelectRemindLater_LeavesIntervalToUser()
    {
        using var settings = new AutoUpdaterSettings();
        UpdateInfoEventArgs updateInfo = CreateUpdateInfo();
        // A mandatory update skips the skipped-version and reminder reads, so the test never touches the registry.
        updateInfo.Mandatory.Value = true;
        UpdateInfoEventArgs report = null;
        AutoUpdater.Synchronous = true;
        AutoUpdater.LetUserSelectRemindLater = true;
        AutoUpdater.ParseUpdateInfoEvent += args => args.UpdateInfo = updateInfo;
        AutoUpdater.CheckForUpdateEvent += args => report = args;

        AutoUpdater.Start(null, typeof(UpdateCheckTests).Assembly);

        Assert.Null(report.Settings!.ReminderAfter);
    }
#pragma warning restore CS0618
}