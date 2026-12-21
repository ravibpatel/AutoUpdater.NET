using System;
using Microsoft.Win32;

namespace AutoUpdaterDotNET.IntegrationTests.Helpers;

/// <summary>
///     A new key name under HKEY_CURRENT_USER, deleted with everything in it when disposed.
/// </summary>
internal sealed class TempRegistryKey : IDisposable
{
    private const string Parent = @"Software\AutoUpdater.NET.IntegrationTests";

    public string Path { get; } = $@"{Parent}\{Guid.NewGuid():N}";

    public void Dispose()
    {
        Registry.CurrentUser.DeleteSubKeyTree(Path, false);

        // The parent key is left only when another test still uses it.
        using RegistryKey parent = Registry.CurrentUser.OpenSubKey(Parent);
        if (parent is { SubKeyCount: 0 })
        {
            Registry.CurrentUser.DeleteSubKey(Parent, false);
        }
    }

    public void SetValue(string name, string value)
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(Path);
        key?.SetValue(name, value);
    }
}