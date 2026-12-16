using System;

namespace AutoUpdaterDotNET;

/// <summary>
///     Provides a mechanism for storing AutoUpdater state between sessions.
/// </summary>
[Obsolete("Implement IUpdaterStorage instead.")]
public interface IPersistenceProvider : IUpdaterStorage
{
}
