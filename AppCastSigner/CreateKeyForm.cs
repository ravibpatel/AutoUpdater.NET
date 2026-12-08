using System;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Forms;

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
            ? string.Format(Properties.Resources.PasswordTooShortMessage, MinimumPasswordLength)
            : string.Empty);
        errorProvider.SetError(textBoxConfirmPassword,
            mismatch ? Properties.Resources.PasswordMismatchMessage : string.Empty);
        if (tooShort || mismatch)
        {
            (tooShort ? textBoxPassword : textBoxConfirmPassword).Focus();
            return;
        }

        using var dialog = new SaveFileDialog();
        dialog.Title = Properties.Resources.SavePrivateKeyTitle;
        dialog.Filter = Properties.Resources.PrivateKeySaveFilter;
        dialog.DefaultExt = "pem";
        dialog.FileName = "AppCast.private.pem";
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        string privateKeyPath = dialog.FileName;
        string publicKeyPath = GetPublicKeyPath(privateKeyPath);
        if (File.Exists(publicKeyPath) &&
            MessageBox.Show(this,
                string.Format(Properties.Resources.ReplacePublicKeyMessage, Path.GetFileName(publicKeyPath)), Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return;
        }

        UseWaitCursor = true;
        try
        {
            using ECDsa key = KeyFile.Create();
            KeyFile.Save(key, Password, privateKeyPath, publicKeyPath);
            PrivateKeyPath = privateKeyPath;
            DialogResult = DialogResult.OK;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, exception.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            UseWaitCursor = false;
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
