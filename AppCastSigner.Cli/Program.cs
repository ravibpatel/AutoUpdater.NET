using System;
using System.IO;
using System.Security.Cryptography;
using AppCastSigner.Cli.Properties;
using AppCastSigner.Properties;

namespace AppCastSigner.Cli;

/// <summary>
///     Creates keys and signs AppCast files like AppCastSigner, but from the command line and without any window, so
///     build scripts and AI agents can run it.
/// </summary>
internal static class Program
{
    private const string PasswordVariable = "APPCASTSIGNER_PASSWORD";

    // Kept in step with the switch in Main, so ReadValue can tell when a value was left out.
    private static readonly string[] Options = ["--create-key", "--sign", "--key", "--password", "--force", "--help"];

    private static int Main(string[] args)
    {
        try
        {
            string newKeyPath = null;
            string filePath = null;
            string privateKeyPath = null;
            string password = null;
            var force = false;

            for (var index = 0; index < args.Length; index++)
            {
                switch (args[index].ToLowerInvariant())
                {
                    case "--create-key":
                        newKeyPath = ReadValue();
                        break;
                    case "--sign":
                        filePath = ReadValue();
                        break;
                    case "--key":
                        privateKeyPath = ReadValue();
                        break;
                    case "--password":
                        password = ReadValue();
                        break;
                    case "--force":
                        force = true;
                        break;
                    case "--help":
                        Console.WriteLine(Resources.Usage, KeyFile.MinimumPasswordLength);
                        return 0;
                    default:
                        return Fail(string.Format(Resources.UnknownArgumentMessage, args[index]));
                }

                // The value is missing when the command line ends here or the next argument is one of the options.
                string ReadValue()
                {
                    return index + 1 == args.Length || Options.Contains(args[index + 1].ToLowerInvariant())
                        ? throw new ArgumentException(string.Format(Resources.MissingValueMessage, args[index]))
                        : args[++index];
                }
            }

            bool creatingKey = newKeyPath != null && filePath == null && privateKeyPath == null;
            bool signing = filePath != null && privateKeyPath != null && newKeyPath == null;
            if (!creatingKey && !signing)
            {
                return Fail(Resources.MissingOptionsMessage);
            }

            // A password on the command line is meant for this run, so it wins over the environment variable.
            password ??= Environment.GetEnvironmentVariable(PasswordVariable);
            if (string.IsNullOrEmpty(password))
            {
                return Fail(string.Format(Resources.NoPasswordMessage, PasswordVariable));
            }

            return creatingKey
                ? CreateKey(newKeyPath, password, force)
                : Sign(filePath, privateKeyPath, password, force);
        }
        catch (Exception exception) when (UserInterface.IsUserError(exception))
        {
            return Fail(exception.Message);
        }
    }

    private static int CreateKey(string privateKeyPath, string password, bool force)
    {
        if (password.Length < KeyFile.MinimumPasswordLength)
        {
            return Fail(string.Format(Messages.PasswordTooShortMessage, KeyFile.MinimumPasswordLength));
        }

        // The full path is used from here on, so the output says exactly where the key files went.
        privateKeyPath = Path.GetFullPath(privateKeyPath);

        // Save writes the public key first, so a folder would only fail after leaving a stray public key behind.
        if (Directory.Exists(privateKeyPath))
        {
            return Fail(string.Format(Resources.KeyPathIsFolderMessage, privateKeyPath));
        }

        string publicKeyPath = KeyFile.GetPublicKeyPath(privateKeyPath);
        string warning = UserInterface.GetReplaceWarning(privateKeyPath, publicKeyPath);
        if (warning != null && !force && !Confirm(warning))
        {
            return Fail(Resources.KeyNotCreatedMessage);
        }

        using ECDsa key = KeyFile.Create();
        KeyFile.Save(key, password, privateKeyPath, publicKeyPath);
        Console.WriteLine(Resources.KeyCreatedMessage, privateKeyPath, publicKeyPath);
        Console.WriteLine(Resources.PublicKeyMessage, KeyFile.GetPublicKey(key));
        return 0;
    }

    private static int Sign(string filePath, string privateKeyPath, string password, bool force)
    {
        byte[] data = File.ReadAllBytes(filePath);
        AppCastFile appCastFile = AppCastFile.Parse(data, out bool isXml);

        // The window refuses to save these values, so a file signed as it is gets the same checks.
        appCastFile?.Validate();

        using ECDsa key = KeyFile.Load(privateKeyPath, password);

        // These are the questions that Sign existing asks in the window.
        if (!isXml && !force && !Confirm(Messages.SignNotXmlMessage))
        {
            return Fail(Resources.NotSignedMessage);
        }

        // Only an AppCast file's checksum can be read here. JSON and other XML go to the app's own parser.
        if (appCastFile != null && !appCastFile.HasChecksum() && !force &&
            !Confirm(UserInterface.GetMissingChecksumMessage(appCastFile)))
        {
            return Fail(Resources.NotSignedMessage);
        }

        File.WriteAllBytes(filePath, KeyFile.Sign(data, key));
        Console.WriteLine(Resources.SignedMessage, Path.GetFullPath(filePath));
        Console.WriteLine(Resources.PublicKeyMessage, KeyFile.GetPublicKey(key));
        return 0;
    }

    // Asks like the window's Yes/No dialogs, where "No" is the default. Without a terminal, such as under an AI agent,
    // no one can answer, so the answer is no. The y and n answers aren't translated, like the option names.
    private static bool Confirm(string question)
    {
        Console.Error.Write($"{question} [y/N] ");
        if (Console.IsInputRedirected)
        {
            Console.Error.WriteLine(Resources.NoTerminalAnswer);
            return false;
        }

        return Console.ReadLine()?.Trim().ToLowerInvariant() is "y" or "yes";
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine(message);
        return 1;
    }
}