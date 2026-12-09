using System;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Forms;
using AppCastSigner.Properties;

namespace AppCastSigner;

/// <summary>
///     Creates a new key pair and saves it as a password-protected private key and a public key file.
/// </summary>
public partial class CreateKeyForm : Form
{
    private const int MinimumPasswordLength = 8;

    public CreateKeyForm()
    {
        InitializeComponent();
    }

    public string Password => textBoxPassword.Text;

    public string PrivateKeyPath { get; private set; }

    // Editing either box can fix a mismatch, so both errors are cleared.
    private void FieldTextChanged(object sender, EventArgs e)
    {
        errorProvider.SetError(textBoxPassword, string.Empty);
        errorProvider.SetError(textBoxConfirmPassword, string.Empty);
    }

    private void ButtonCreateClick(object sender, EventArgs e)
    {
        bool tooShort = textBoxPassword.TextLength < MinimumPasswordLength;
        bool mismatch = textBoxConfirmPassword.Text != textBoxPassword.Text;
        errorProvider.SetError(textBoxPassword, tooShort
            ? string.Format(Resources.PasswordTooShortMessage, MinimumPasswordLength)
            : string.Empty);
        errorProvider.SetError(textBoxConfirmPassword,
            mismatch ? Resources.PasswordMismatchMessage : string.Empty);
        if (tooShort || mismatch)
        {
            (tooShort ? textBoxPassword : textBoxConfirmPassword).Focus();
            return;
        }

        using var dialog = new SaveFileDialog();
        dialog.Title = Resources.SavePrivateKeyTitle;
        dialog.Filter = Resources.PrivateKeySaveFilter;
        dialog.DefaultExt = "pem";
        dialog.FileName = "AppCast.private.pem";

        // The warning below replaces the dialog's own prompt, as it also says what replacing a private key breaks.
        dialog.OverwritePrompt = false;
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        // A public key is saved next to its private key, so the private key's warning covers both files.
        string privateKeyPath = dialog.FileName;
        string publicKeyPath = GetPublicKeyPath(privateKeyPath);

        string warning = null;
        if (File.Exists(privateKeyPath))
        {
            warning = string.Format(Resources.ReplacePrivateKeyMessage, Path.GetFileName(privateKeyPath));
        }
        else if (File.Exists(publicKeyPath))
        {
            warning = string.Format(Resources.ReplacePublicKeyMessage, Path.GetFileName(publicKeyPath));
        }

        if (warning != null &&
            MessageBox.Show(this, warning, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return;
        }

        Cursor.Current = Cursors.WaitCursor;
        try
        {
            using ECDsa key = KeyFile.Create();
            KeyFile.Save(key, Password, privateKeyPath, publicKeyPath);
            PrivateKeyPath = privateKeyPath;
            DialogResult = DialogResult.OK;
        }
        catch (Exception exception) when (MainForm.IsUserError(exception))
        {
            MessageBox.Show(this, exception.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor.Current = Cursors.Default;
        }
    }

    // The public key is saved next to the private key, as "name.public.txt" for "name.private.pem".
    private static string GetPublicKeyPath(string privateKeyPath)
    {
        const string privateSuffix = ".private";
        string name = Path.GetFileNameWithoutExtension(privateKeyPath);
        if (name.EndsWith(privateSuffix, StringComparison.OrdinalIgnoreCase))
        {
            name = name[..^privateSuffix.Length];
        }

        return Path.Combine(Path.GetDirectoryName(privateKeyPath) ?? string.Empty, $"{name}.public.txt");
    }
}