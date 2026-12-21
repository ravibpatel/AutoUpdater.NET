using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using AppCastSigner;
using AppCastSigner.Properties;
using AutoUpdaterDotNET.IntegrationTests.Helpers;
using AutoUpdaterDotNET.Tests;
using Xunit;
using CliResources = AppCastSigner.Cli.Properties.Resources;

namespace AutoUpdaterDotNET.IntegrationTests.AppCastSigner;

public class AppCastSignerCliTests
{
    private const string PasswordVariable = "APPCASTSIGNER_PASSWORD";
    private const string Password = "password";

    // One character shorter than KeyFile.MinimumPasswordLength.
    private const string ShortPassword = "1234567";

    private const string PrivateKeyName = "AppCast.private.pem";
    private const string PublicKeyName = "AppCast.public.txt";
    private const string AppCastName = "update.xml";
    private const string Version = "2.0.0.0";
    private const string SignatureLineStart = "<!-- AutoUpdater.NET signature:";

    // The SHA256 of the ASCII text "update". Without --force, the CLI only signs an AppCast with a checksum.
    private const string Checksum = "2937013f2181810606b2a799b05bda2849f3e369a20982a4138f0e0a55984ce4";

    private const string AppCast =
        $"<item><version>{Version}</version><url>https://example.com/update.zip</url>" +
        $"<checksum>{Checksum}</checksum></item>\n";

    private const string AppCastWithoutChecksum =
        $"<item><version>{Version}</version><url>https://example.com/update.zip</url></item>\n";

    private static readonly string CliPath = typeof(AppCastSignerCliTests).Assembly
        .GetCustomAttributes<AssemblyMetadataAttribute>()
        .Single(attribute => attribute.Key == "AppCastSignerCliPath").Value;

    public static readonly TheoryData<string[]> IncompleteOptions =
    [
        Array.Empty<string>(),
        new[] { "--force" },
        new[] { "--sign", AppCastName },
        new[] { "--create-key", PrivateKeyName, "--sign", AppCastName },
        new[] { "--create-key", PrivateKeyName, "--key", PrivateKeyName }
    ];

    /// <summary>
    ///     Runs the CLI in the folder. Its input is redirected, so it answers every question with no, as it does without
    ///     a terminal. The password variable is only set when a test gives one, so the user's own can't change results.
    /// </summary>
    private static CliResult RunCli(TempFolder folder, string[] arguments, string passwordVariable = null)
    {
        var startInfo = new ProcessStartInfo(CliPath)
        {
            WorkingDirectory = folder.Path,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        foreach (string argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        startInfo.Environment.Remove(PasswordVariable);
        if (passwordVariable != null)
        {
            startInfo.Environment[PasswordVariable] = passwordVariable;
        }

        using Process process = Process.Start(startInfo)!;
        process.StandardInput.Close();
        Task<string> output = process.StandardOutput.ReadToEndAsync();
        Task<string> error = process.StandardError.ReadToEndAsync();
        process.WaitForExit();
        return new CliResult(process.ExitCode, output.Result, error.Result);
    }

    // Creates the key with AppCastSigner's own code, which is quicker than running the CLI.
    private static string CreateKey(TempFolder folder)
    {
        using ECDsa key = KeyFile.Create();
        KeyFile.Save(key, Password, folder.GetPath(PrivateKeyName), folder.GetPath(PublicKeyName));
        return KeyFile.GetPublicKey(key);
    }

    // The CLI ends every message with a line break.
    private static string Lines(params string[] messages)
    {
        return string.Concat(messages.Select(message => message + Environment.NewLine));
    }

    private static string GetRefusal(string question, string result)
    {
        return Lines($"{question} [y/N] {CliResources.NoTerminalAnswer}", result);
    }

    [Fact]
    public void Help_NoOtherOption_PrintsUsage()
    {
        using var folder = new TempFolder();

        CliResult result = RunCli(folder, ["--help"]);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(Lines(string.Format(CliResources.Usage, KeyFile.MinimumPasswordLength)), result.Output);
    }

    [Fact]
    public void Help_OptionInOtherCase_PrintsUsage()
    {
        using var folder = new TempFolder();

        CliResult result = RunCli(folder, ["--HELP"]);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(Lines(string.Format(CliResources.Usage, KeyFile.MinimumPasswordLength)), result.Output);
    }

    [Fact]
    public void Main_UnknownArgument_FailsNamingIt()
    {
        using var folder = new TempFolder();

        CliResult result = RunCli(folder, ["--bogus"]);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(Lines(string.Format(CliResources.UnknownArgumentMessage, "--bogus")), result.Error);
    }

    [Theory]
    [InlineData("--create-key")]
    [InlineData("--create-key", "--force")]
    [InlineData("--create-key", "--FORCE")]
    public void Main_MissingValue_FailsNamingOption(params string[] arguments)
    {
        using var folder = new TempFolder();

        CliResult result = RunCli(folder, arguments);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(Lines(string.Format(CliResources.MissingValueMessage, "--create-key")), result.Error);
    }

    [Theory]
    [MemberData(nameof(IncompleteOptions))]
    public void Main_IncompleteOptions_FailsAskingForThem(string[] arguments)
    {
        using var folder = new TempFolder();

        CliResult result = RunCli(folder, arguments, Password);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(Lines(CliResources.MissingOptionsMessage), result.Error);
    }

    [Fact]
    public void CreateKey_PasswordOption_CreatesKey()
    {
        using var folder = new TempFolder();

        CliResult result = RunCli(folder, ["--create-key", PrivateKeyName, "--password", Password]);

        Assert.Equal(0, result.ExitCode);
        Assert.True(File.Exists(folder.GetPath(PrivateKeyName)));
    }

    [Fact]
    public void CreateKey_PasswordVariable_CreatesKey()
    {
        using var folder = new TempFolder();

        CliResult result = RunCli(folder, ["--create-key", PrivateKeyName], Password);

        Assert.Equal(0, result.ExitCode);
        Assert.True(File.Exists(folder.GetPath(PrivateKeyName)));
    }

    [Fact]
    public void Sign_PasswordOptionAndVariable_UsesOption()
    {
        using var folder = new TempFolder();
        CreateKey(folder);
        folder.CreateFile(AppCastName, Encoding.UTF8.GetBytes(AppCast));

        CliResult result = RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName, "--password", Password],
            "wrong password");

        Assert.Equal(0, result.ExitCode);
    }

    [Fact]
    public void CreateKey_NoPassword_FailsNamingVariable()
    {
        using var folder = new TempFolder();

        CliResult result = RunCli(folder, ["--create-key", PrivateKeyName]);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(Lines(string.Format(CliResources.NoPasswordMessage, PasswordVariable)), result.Error);
    }

    [Fact]
    public void CreateKey_EmptyPassword_FailsNamingVariable()
    {
        using var folder = new TempFolder();

        CliResult result = RunCli(folder, ["--create-key", PrivateKeyName, "--password", ""]);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(Lines(string.Format(CliResources.NoPasswordMessage, PasswordVariable)), result.Error);
    }

    [Fact]
    public void CreateKey_NewPath_PrintsFullPathsAndPublicKey()
    {
        using var folder = new TempFolder();

        CliResult result = RunCli(folder, ["--create-key", PrivateKeyName], Password);

        string publicKey = File.ReadAllText(folder.GetPath(PublicKeyName));
        Assert.Equal(Lines(
            string.Format(CliResources.KeyCreatedMessage, folder.GetPath(PrivateKeyName),
                folder.GetPath(PublicKeyName)),
            string.Format(CliResources.PublicKeyMessage, publicKey)), result.Output);
    }

    [Fact]
    public void CreateKey_NewPath_SavesKeyThatLoadsWithPassword()
    {
        using var folder = new TempFolder();

        RunCli(folder, ["--create-key", PrivateKeyName], Password);

        using ECDsa key = KeyFile.Load(folder.GetPath(PrivateKeyName), Password);
        Assert.Equal(File.ReadAllText(folder.GetPath(PublicKeyName)), KeyFile.GetPublicKey(key));
    }

    [Fact]
    public void CreateKey_ShortPassword_FailsWithoutCreatingFiles()
    {
        using var folder = new TempFolder();

        CliResult result = RunCli(folder, ["--create-key", PrivateKeyName], ShortPassword);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(Lines(string.Format(Messages.PasswordTooShortMessage, KeyFile.MinimumPasswordLength)),
            result.Error);
        Assert.Empty(Directory.GetFileSystemEntries(folder.Path));
    }

    [Fact]
    public void CreateKey_PathIsFolder_FailsWithoutCreatingPublicKey()
    {
        using var folder = new TempFolder();
        Directory.CreateDirectory(folder.GetPath(PrivateKeyName));

        CliResult result = RunCli(folder, ["--create-key", PrivateKeyName], Password);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(Lines(string.Format(CliResources.KeyPathIsFolderMessage, folder.GetPath(PrivateKeyName))),
            result.Error);
        Assert.False(File.Exists(folder.GetPath(PublicKeyName)));
    }

    [Fact]
    public void CreateKey_PrivateKeyExistsWithoutForce_RefusesAndKeepsIt()
    {
        using var folder = new TempFolder();
        string publicKey = CreateKey(folder);

        CliResult result = RunCli(folder, ["--create-key", PrivateKeyName], Password);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(GetRefusal(string.Format(Messages.ReplacePrivateKeyMessage, PrivateKeyName),
            CliResources.KeyNotCreatedMessage), result.Error);
        Assert.Equal(publicKey, File.ReadAllText(folder.GetPath(PublicKeyName)));
    }

    [Fact]
    public void CreateKey_OnlyPublicKeyExistsWithoutForce_RefusesAndKeepsIt()
    {
        using var folder = new TempFolder();
        string publicKeyPath = folder.CreateFile(PublicKeyName, "old"u8.ToArray());

        CliResult result = RunCli(folder, ["--create-key", PrivateKeyName], Password);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(GetRefusal(string.Format(Messages.ReplacePublicKeyMessage, PublicKeyName),
            CliResources.KeyNotCreatedMessage), result.Error);
        Assert.Equal("old", File.ReadAllText(publicKeyPath));
    }

    [Theory]
    [InlineData(PrivateKeyName)]
    [InlineData(PublicKeyName)]
    public void CreateKey_KeyFileExistsWithForce_ReplacesIt(string existingFile)
    {
        using var folder = new TempFolder();
        folder.CreateFile(existingFile, "old"u8.ToArray());

        CliResult result = RunCli(folder, ["--create-key", PrivateKeyName, "--force"], Password);

        Assert.Equal(0, result.ExitCode);
        Assert.NotEqual("old", File.ReadAllText(folder.GetPath(existingFile)));
    }

    [Fact]
    public void Sign_AppCast_PrintsFullPathAndPublicKey()
    {
        using var folder = new TempFolder();
        string publicKey = CreateKey(folder);
        string path = folder.CreateFile(AppCastName, Encoding.UTF8.GetBytes(AppCast));

        CliResult result = RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName], Password);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(Lines(string.Format(CliResources.SignedMessage, path),
            string.Format(CliResources.PublicKeyMessage, publicKey)), result.Output);
        Assert.Empty(result.Error);
    }

    [Fact]
    public void Sign_AppCast_AutoUpdaterAcceptsIt()
    {
        using var settings = new AutoUpdaterSettings();
        using var folder = new TempFolder();
        using var server = new FakeHttpServer();
        settings.Builder.WithPublicKey(CreateKey(folder));
        string path = folder.CreateFile(AppCastName, Encoding.UTF8.GetBytes(AppCast));
        RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName], Password);
        server.Responses[$"/{AppCastName}"] = FakeHttpServer.Ok(File.ReadAllBytes(path));

        UpdateInfoEventArgs report = settings.Check(server.GetUrl($"/{AppCastName}"));

        Assert.Null(report.Error);
        Assert.Equal(Version, report.CurrentVersion);
    }

    [Fact]
    public void Sign_SignedFile_KeepsOneSignatureLine()
    {
        using var folder = new TempFolder();
        CreateKey(folder);
        string path = folder.CreateFile(AppCastName, Encoding.UTF8.GetBytes(AppCast));
        RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName], Password);

        RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName], Password);

        Assert.Single(File.ReadAllLines(path), line => line.StartsWith(SignatureLineStart));
    }

    [Fact]
    public void Sign_MissingFile_FailsNamingIt()
    {
        using var folder = new TempFolder();
        CreateKey(folder);

        CliResult result = RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName], Password);

        Assert.Equal(1, result.ExitCode);
        Assert.Contains(folder.GetPath(AppCastName), result.Error);
    }

    [Fact]
    public void Sign_FileNotUtf8_FailsWithoutChangingIt()
    {
        using var folder = new TempFolder();
        CreateKey(folder);
        byte[] content = Encoding.Latin1.GetBytes(
            "<item><version>2.0.0.0</version><url>https://example.com/update.zip</url><args>é</args></item>\n");
        string path = folder.CreateFile(AppCastName, content);

        CliResult result = RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName], Password);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(Lines(Messages.NotUtf8Message), result.Error);
        Assert.Equal(content, File.ReadAllBytes(path));
    }

    [Fact]
    public void Sign_InvalidUpdateInformation_FailsWithoutChangingIt()
    {
        const string invalidAppCast = "<item><version>two</version><url>https://example.com/update.zip</url></item>\n";
        using var folder = new TempFolder();
        CreateKey(folder);
        string path = folder.CreateFile(AppCastName, Encoding.UTF8.GetBytes(invalidAppCast));

        CliResult result = RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName], Password);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(Lines(Messages.InvalidFileVersionMessage), result.Error);
        Assert.Equal(invalidAppCast, File.ReadAllText(path));
    }

    [Fact]
    public void Sign_BrokenXml_FailsWithoutChangingIt()
    {
        const string brokenAppCast = "<item><version>2.0.0.0</item>\n";
        using var folder = new TempFolder();
        CreateKey(folder);
        string path = folder.CreateFile(AppCastName, Encoding.UTF8.GetBytes(brokenAppCast));

        CliResult result = RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName], Password);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(brokenAppCast, File.ReadAllText(path));
    }

    [Fact]
    public void Sign_WrongPassword_FailsWithoutChangingFile()
    {
        using var folder = new TempFolder();
        CreateKey(folder);
        string path = folder.CreateFile(AppCastName, Encoding.UTF8.GetBytes(AppCast));

        CliResult result = RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName], "wrong password");

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(Lines(Messages.WrongPasswordOrKeyMessage), result.Error);
        Assert.Equal(AppCast, File.ReadAllText(path));
    }

    [Fact]
    public void Sign_KeyFileIsNoKey_Fails()
    {
        using var folder = new TempFolder();
        folder.CreateFile(PrivateKeyName, "not a key"u8.ToArray());
        folder.CreateFile(AppCastName, Encoding.UTF8.GetBytes(AppCast));

        CliResult result = RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName], Password);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(Lines(Messages.WrongPasswordOrKeyMessage), result.Error);
    }

    [Fact]
    public void Sign_NotXmlWithoutForce_RefusesWithoutChangingIt()
    {
        const string json = "{\"version\":\"2.0.0.0\"}\n";
        using var folder = new TempFolder();
        CreateKey(folder);
        string path = folder.CreateFile(AppCastName, Encoding.UTF8.GetBytes(json));

        CliResult result = RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName], Password);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(GetRefusal(Messages.SignNotXmlMessage, CliResources.NotSignedMessage), result.Error);
        Assert.Equal(json, File.ReadAllText(path));
    }

    [Fact]
    public void Sign_NotXmlWithForce_SignsIt()
    {
        using var folder = new TempFolder();
        CreateKey(folder);
        folder.CreateFile(AppCastName, "{\"version\":\"2.0.0.0\"}\n"u8.ToArray());

        CliResult result = RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName, "--force"], Password);

        Assert.Equal(0, result.ExitCode);
    }

    [Fact]
    public void Sign_XmlWithOtherRootElement_SignsWithoutAsking()
    {
        using var folder = new TempFolder();
        CreateKey(folder);
        folder.CreateFile(AppCastName, "<update><version>2.0.0.0</version></update>\n"u8.ToArray());

        CliResult result = RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName], Password);

        Assert.Equal(0, result.ExitCode);
        Assert.Empty(result.Error);
    }

    [Fact]
    public void Sign_NoChecksumWithoutForce_RefusesWithoutChangingIt()
    {
        using var folder = new TempFolder();
        CreateKey(folder);
        string path = folder.CreateFile(AppCastName, Encoding.UTF8.GetBytes(AppCastWithoutChecksum));

        CliResult result = RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName], Password);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(GetRefusal(string.Format(Messages.SaveAnywayMessage, Messages.MissingChecksumMessage),
            CliResources.NotSignedMessage), result.Error);
        Assert.Equal(AppCastWithoutChecksum, File.ReadAllText(path));
    }

    [Fact]
    public void Sign_ForcedDownloadWithoutChecksumWithoutForce_RefusesExplainingForcedDownload()
    {
        using var folder = new TempFolder();
        CreateKey(folder);
        folder.CreateFile(AppCastName, Encoding.UTF8.GetBytes(
            "<item><version>2.0.0.0</version><url>https://example.com/update.zip</url>" +
            "<mandatory mode=\"2\">true</mandatory></item>\n"));

        CliResult result = RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName], Password);

        Assert.Equal(1, result.ExitCode);
        Assert.Equal(GetRefusal(
            string.Format(Messages.SaveAnywayMessage, Messages.MissingChecksumForcedDownloadMessage),
            CliResources.NotSignedMessage), result.Error);
    }

    [Fact]
    public void Sign_NoChecksumWithForce_SignsIt()
    {
        using var folder = new TempFolder();
        CreateKey(folder);
        folder.CreateFile(AppCastName, Encoding.UTF8.GetBytes(AppCastWithoutChecksum));

        CliResult result = RunCli(folder, ["--sign", AppCastName, "--key", PrivateKeyName, "--force"], Password);

        Assert.Equal(0, result.ExitCode);
    }

    private sealed class CliResult(int exitCode, string output, string error)
    {
        public int ExitCode { get; } = exitCode;

        public string Output { get; } = output;

        public string Error { get; } = error;
    }
}