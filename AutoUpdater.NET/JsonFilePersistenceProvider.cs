using System;

namespace AutoUpdaterDotNET;

/// <summary>
///     Provides a mechanism for storing AutoUpdater state between sessions on a JSON formatted file.
/// </summary>
[Obsolete("Use JsonFileStorage instead.")]
public class JsonFilePersistenceProvider : JsonFileStorage, IPersistenceProvider
{
    /// <summary>
    ///     Initializes a new instance of the JsonFilePersistenceProvider class.
    /// </summary>
    public JsonFilePersistenceProvider(string jsonPath) : base(jsonPath)
    {
    }
}
