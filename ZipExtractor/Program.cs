using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

// P/Invoked DLLs such as rstrtmgr.dll are only loaded from System32, never from the folder ZipExtractor.exe runs
// from, which is usually a temp folder, or a download folder that other programs can write to.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

namespace ZipExtractor;

internal static class Program
{
    private const uint LoadLibrarySearchSystem32 = 0x00000800;

    /// <summary>
    ///     The main entry point for the application.
    /// </summary>
    [STAThread]
    private static void Main()
    {
        // DLLs that Windows or .NET load by name from here on are also only looked up in System32.
        try
        {
            SetDefaultDllDirectories(LoadLibrarySearchSystem32);
        }
        catch (EntryPointNotFoundException)
        {
            // Windows 7 without update KB2533623 doesn't have this function.
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new FormMain());
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetDefaultDllDirectories(uint directoryFlags);
}
