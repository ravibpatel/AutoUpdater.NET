#nullable enable annotations

using System;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace AutoUpdaterDotNET;

/// <summary>
///     Provides a mechanism for storing AutoUpdater state between sessions on a JSON formatted file.
/// </summary>
public class JsonFileStorage : IUpdaterStorage
{
    /// <summary>
    ///     Initializes a new instance of the JsonFileStorage class.
    /// </summary>
    /// <param name="jsonPath">Path of the JSON file that stores the state.</param>
    public JsonFileStorage(string jsonPath)
    {
        FileName = jsonPath;
        PersistedValues = ReadFile();
    }

    /// <summary>
    ///     Path for the JSON formatted file.
    /// </summary>
    private string FileName { get; }

    /// <summary>
    /// </summary>
    private PersistedValues PersistedValues { get; }

    /// <inheritdoc />
    public Version? GetSkippedVersion()
    {
        return PersistedValues.SkippedVersion;
    }

    /// <inheritdoc />
    public DateTime? GetRemindLater()
    {
        return PersistedValues.RemindLaterAt;
    }

    /// <inheritdoc />
    public void SetSkippedVersion(Version? version)
    {
        PersistedValues.SkippedVersion = version;
        Save();
    }

    /// <inheritdoc />
    public void SetRemindLater(DateTime? remindLaterAt)
    {
        PersistedValues.RemindLaterAt = remindLaterAt;
        Save();
    }

    /// <summary>
    ///     Stores applied modifications into the JSON formatted file given to the constructor.
    /// </summary>
    private void Save()
    {
        string json;

        using (var stream = new MemoryStream())
        {
            var serializer = new DataContractJsonSerializer(PersistedValues.GetType());
            serializer.WriteObject(stream, PersistedValues);

            using (var reader = new StreamReader(stream))
            {
                stream.Seek(0, SeekOrigin.Begin);
                json = reader.ReadToEnd();
            }
        }

        File.WriteAllText(FileName, json);
    }

    /// <summary>
    ///     Reads a JSON formatted file and returns an initialized instance of the class PersistedValues.
    /// </summary>
    /// <remarks>The function creates a new instance, initialized with default parameters, in case the file does not exist.</remarks>
    private PersistedValues ReadFile()
    {
        PersistedValues? jsonFile = null;

        if (File.Exists(FileName))
        {
            using var stream = new MemoryStream(Encoding.UTF8.GetBytes(File.ReadAllText(FileName)));
            var serializer =
                new DataContractJsonSerializer(typeof(PersistedValues));
            jsonFile = (PersistedValues) serializer.ReadObject(stream);
        }

        return jsonFile ?? new PersistedValues();
    }
}