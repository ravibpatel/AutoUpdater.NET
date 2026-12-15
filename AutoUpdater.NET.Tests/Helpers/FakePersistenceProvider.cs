using System;

namespace AutoUpdaterDotNET.Tests;

/// <summary>
///     Keeps the skipped version and the reminder in memory.
/// </summary>
internal sealed class FakePersistenceProvider : IPersistenceProvider
{
    public Version SkippedVersion { get; set; }

    public DateTime? RemindLaterAt { get; set; }

    public Version GetSkippedVersion()
    {
        return SkippedVersion;
    }

    public DateTime? GetRemindLater()
    {
        return RemindLaterAt;
    }

    public void SetSkippedVersion(Version version)
    {
        SkippedVersion = version;
    }

    public void SetRemindLater(DateTime? remindLaterAt)
    {
        RemindLaterAt = remindLaterAt;
    }
}