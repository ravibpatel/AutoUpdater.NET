using System;

namespace AutoUpdaterDotNET;

/// <summary>
///     Enum representing remind later time span.
/// </summary>
[Obsolete("Pass a TimeSpan to AutoUpdater.Create(appCastUrl).WithRemindLater() instead.")]
public enum RemindLaterFormat
{
    /// <summary>
    ///     Represents the time span in minutes.
    /// </summary>
    Minutes,

    /// <summary>
    ///     Represents the time span in hours.
    /// </summary>
    Hours,

    /// <summary>
    ///     Represents the time span in days.
    /// </summary>
    Days
}
