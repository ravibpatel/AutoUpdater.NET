using System;

namespace AutoUpdaterDotNET;

/// <summary>
///     Provides a mechanism for storing AutoUpdater state between sessions based on storing data on the Windows Registry.
/// </summary>
[Obsolete("Use RegistryStorage instead.")]
public class RegistryPersistenceProvider : RegistryStorage, IPersistenceProvider
{
    /// <summary>
    ///     Initializes a new instance of the RegistryPersistenceProvider class indicating the path for the Windows registry
    ///     key to use for storing the data.
    /// </summary>
    /// <param name="registryLocation"></param>
    public RegistryPersistenceProvider(string registryLocation) : base(registryLocation)
    {
    }
}
