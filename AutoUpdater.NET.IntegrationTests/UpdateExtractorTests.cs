using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AutoUpdaterDotNET.IntegrationTests.Helpers;
using Xunit;
using ZipExtractor;

namespace AutoUpdaterDotNET.IntegrationTests;

public class UpdateExtractorTests
{
    private const string AppFolder = "app";
    private const string ExeName = "MyApp.exe";
    private const string ExePath = @"app\MyApp.exe";

    /// <summary>
    ///     Creates a zip whose files each hold their own entry name. Names ending with "/" are folders.
    /// </summary>
    private static string CreateZip(string path, params string[] entryNames)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        using ZipArchive archive = ZipFile.Open(path, ZipArchiveMode.Create);
        foreach (string entryName in entryNames)
        {
            ZipArchiveEntry entry = archive.CreateEntry(entryName);
            if (!entryName.EndsWith("/", StringComparison.Ordinal))
            {
                using var writer = new StreamWriter(entry.Open());
                writer.Write(entryName);
            }
        }

        return path;
    }

    private static void CreateJunction(string path, string target)
    {
        using Process process = Process.Start(new ProcessStartInfo("cmd.exe", $"/c mklink /J \"{path}\" \"{target}\"")
        {
            UseShellExecute = false,
            CreateNoWindow = true
        });
        process!.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException($"mklink couldn't create the junction \"{path}\".");
        }
    }

    [Fact]
    public void Extract_Zip_ExtractsEveryFile()
    {
        using var folder = new TempFolder();
        string zipPath = CreateZip(folder.GetPath("update.zip"), ExeName, "data/config.json");

        new UpdateExtractor(zipPath, folder.GetPath(AppFolder)).Extract(false, TestContext.Current.CancellationToken);

        Assert.Equal(ExeName, File.ReadAllText(folder.GetPath(ExePath)));
        Assert.Equal("data/config.json", File.ReadAllText(folder.GetPath(@"app\data\config.json")));
    }

    [Fact]
    public void Extract_LongerExistingFile_ReplacesItWhole()
    {
        using var folder = new TempFolder();
        folder.CreateFile(ExePath, Encoding.ASCII.GetBytes("an older and longer MyApp.exe"));
        string zipPath = CreateZip(folder.GetPath("update.zip"), ExeName);

        new UpdateExtractor(zipPath, folder.GetPath(AppFolder)).Extract(false, TestContext.Current.CancellationToken);

        Assert.Equal(ExeName, File.ReadAllText(folder.GetPath(ExePath)));
    }

    [Fact]
    public void Extract_ReadOnlyFile_ReplacesIt()
    {
        using var folder = new TempFolder();
        string exePath = folder.CreateFile(ExePath, Encoding.ASCII.GetBytes("old"));
        File.SetAttributes(exePath, FileAttributes.ReadOnly);
        string zipPath = CreateZip(folder.GetPath("update.zip"), ExeName);

        new UpdateExtractor(zipPath, folder.GetPath(AppFolder)).Extract(false, TestContext.Current.CancellationToken);

        Assert.Equal(ExeName, File.ReadAllText(exePath));
    }

    [Fact]
    public void Extract_FolderEntry_CreatesEmptyFolder()
    {
        using var folder = new TempFolder();
        string zipPath = CreateZip(folder.GetPath("update.zip"), "logs/");

        new UpdateExtractor(zipPath, folder.GetPath(AppFolder)).Extract(false, TestContext.Current.CancellationToken);

        Assert.True(Directory.Exists(folder.GetPath(@"app\logs")));
    }

    [Fact]
    public void Extract_WithoutClearing_KeepsOtherFiles()
    {
        using var folder = new TempFolder();
        string settingsPath = folder.CreateFile(@"app\settings.ini", []);
        string zipPath = CreateZip(folder.GetPath("update.zip"), ExeName);

        new UpdateExtractor(zipPath, folder.GetPath(AppFolder)).Extract(false, TestContext.Current.CancellationToken);

        Assert.True(File.Exists(settingsPath));
    }

    [Fact]
    public void Extract_Clearing_RemovesOtherFilesAndFolders()
    {
        using var folder = new TempFolder();
        string oldFile = folder.CreateFile(@"app\old.txt", []);
        folder.CreateFile(@"app\plugins\old.dll", []);
        string zipPath = CreateZip(folder.GetPath("update.zip"), ExeName);

        new UpdateExtractor(zipPath, folder.GetPath(AppFolder)).Extract(true, TestContext.Current.CancellationToken);

        Assert.False(File.Exists(oldFile));
        Assert.False(Directory.Exists(folder.GetPath(@"app\plugins")));
        Assert.True(File.Exists(folder.GetPath(ExePath)));
    }

    [Fact]
    public void Extract_ClearingReadOnlyFile_RemovesIt()
    {
        using var folder = new TempFolder();
        string oldFile = folder.CreateFile(@"app\old.txt", []);
        File.SetAttributes(oldFile, FileAttributes.ReadOnly);
        string zipPath = CreateZip(folder.GetPath("update.zip"), ExeName);

        new UpdateExtractor(zipPath, folder.GetPath(AppFolder)).Extract(true, TestContext.Current.CancellationToken);

        Assert.False(File.Exists(oldFile));
    }

    [Fact]
    public void Extract_ClearingWithZipInAppFolder_KeepsZipAndExtracts()
    {
        using var folder = new TempFolder();
        string zipPath = CreateZip(folder.GetPath(@"app\updates\update.zip"), ExeName);

        new UpdateExtractor(zipPath, folder.GetPath(AppFolder)).Extract(true, TestContext.Current.CancellationToken);

        Assert.True(File.Exists(zipPath));
        Assert.True(File.Exists(folder.GetPath(ExePath)));
    }

    [Fact]
    public void Extract_ClearingJunction_RemovesJunctionButNotFilesBehindIt()
    {
        using var folder = new TempFolder();
        string outsideFile = folder.CreateFile(@"outside\keep.txt", []);
        Directory.CreateDirectory(folder.GetPath(AppFolder));
        CreateJunction(folder.GetPath(@"app\link"), folder.GetPath("outside"));
        string zipPath = CreateZip(folder.GetPath("update.zip"), ExeName);

        new UpdateExtractor(zipPath, folder.GetPath(AppFolder)).Extract(true, TestContext.Current.CancellationToken);

        Assert.False(Directory.Exists(folder.GetPath(@"app\link")));
        Assert.True(File.Exists(outsideFile));
    }

    [Theory]
    [InlineData("../evil.txt")]
    [InlineData(@"..\evil.txt")]
    [InlineData("data/../../evil.txt")]
    [InlineData("../app.evil/evil.txt")]
    [InlineData("/evil.txt")]
    [InlineData(@"\evil.txt")]
    [InlineData("C:/evil.txt")]
    [InlineData("C:evil.txt")]
    [InlineData("//server/share/evil.txt")]
    public void Extract_EntryOutsideAppFolder_ThrowsInvalidDataException(string entryName)
    {
        using var folder = new TempFolder();
        string zipPath = CreateZip(folder.GetPath("update.zip"), entryName);
        string extractionPath = folder.GetPath(AppFolder);

        void Extract()
        {
            new UpdateExtractor(zipPath, extractionPath)
                .Extract(false, TestContext.Current.CancellationToken);
        }

        Assert.Throws<InvalidDataException>(Extract);
    }

    [Fact]
    public void Extract_EntryOutsideAppFolder_ChangesNothingOnDisk()
    {
        using var folder = new TempFolder();
        string oldFile = folder.CreateFile(@"app\old.txt", []);
        string zipPath = CreateZip(folder.GetPath("update.zip"), ExeName, "../evil.txt");
        string extractionPath = folder.GetPath(AppFolder);

        void Extract()
        {
            new UpdateExtractor(zipPath, extractionPath)
                .Extract(true, TestContext.Current.CancellationToken);
        }

        Assert.Throws<InvalidDataException>(Extract);
        Assert.True(File.Exists(oldFile));
        Assert.False(File.Exists(folder.GetPath(ExePath)));
        Assert.False(File.Exists(folder.GetPath("evil.txt")));
    }

    [Fact]
    public void Extract_Cancelled_ExtractsNothing()
    {
        using var folder = new TempFolder();
        string zipPath = CreateZip(folder.GetPath("update.zip"), ExeName);

        new UpdateExtractor(zipPath, folder.GetPath(AppFolder)).Extract(false, new CancellationToken(true));

        Assert.False(File.Exists(folder.GetPath(ExePath)));
    }

    [Fact]
    public void Extract_FileReleasedDuringFirstWait_ReplacesIt()
    {
        using var folder = new TempFolder();
        string exePath = folder.CreateFile(ExePath, Encoding.ASCII.GetBytes("old"));
        string zipPath = CreateZip(folder.GetPath("update.zip"), ExeName);
        var lockedFile = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.None);
        _ = Task.Delay(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken)
            .ContinueWith(_ => lockedFile.Dispose(), TestContext.Current.CancellationToken);

        new UpdateExtractor(zipPath, folder.GetPath(AppFolder)).Extract(false, TestContext.Current.CancellationToken);

        Assert.Equal(ExeName, File.ReadAllText(exePath));
    }

    [Fact]
    public void Extract_FileStaysInUseAndUserCancels_AsksAboutItAndThrows()
    {
        using var folder = new TempFolder();
        string exePath = folder.CreateFile(ExePath, Encoding.ASCII.GetBytes("old"));
        string zipPath = CreateZip(folder.GetPath("update.zip"), ExeName);
        using var lockedFile = new FileStream(exePath, FileMode.Open, FileAccess.Read, FileShare.None);
        string askedPath = null;
        var extractor = new UpdateExtractor(zipPath, folder.GetPath(AppFolder))
        {
            FileInUse = (_, path) =>
            {
                askedPath = path;
                return false;
            }
        };

        void Extract()
        {
            extractor.Extract(false, TestContext.Current.CancellationToken);
        }

        Assert.Throws<IOException>(Extract);
        Assert.Equal(exePath, askedPath);
    }
}