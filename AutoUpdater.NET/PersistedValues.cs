using System;
using System.Runtime.Serialization;

namespace AutoUpdaterDotNET;

/// <summary>
///     Provides a way to serialize and deserialize AutoUpdater persisted values.
/// </summary>
[DataContract]
internal class PersistedValues
{
    /// <summary>
    ///     Application version to be skipped.
    /// </summary>
    /// <remarks>The SetSkippedVersion function sets this property and calls the Save() method for making changes permanent.</remarks>
    [DataMember]
    public Version SkippedVersion { get; set; }

    /// <summary>
    ///     Date and time at which the user must be given again the possibility to upgrade the application.
    /// </summary>
    [DataMember]
    public DateTime? RemindLaterAt { get; set; }
}