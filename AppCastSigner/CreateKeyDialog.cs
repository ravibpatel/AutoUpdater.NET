using System;
using System.Security.Cryptography;
using System.Windows.Forms;
using AppCastSigner.Properties;

namespace AppCastSigner;

/// <summary>
///     Creates a new key pair and saves it as a password-protected private key and a public key file.
/// </summary>
public partial class CreateKeyDialog : Form
{
    public CreateKeyDialog()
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
        bool tooShort = textBoxPassword.TextLength < KeyFile.MinimumPasswordLength;
        bool mismatch = textBoxConfirmPassword.Text != textBoxPassword.Text;
        errorProvider.SetError(textBoxPassword, tooShort
            ? string.Format(Messages.PasswordTooShortMessage, KeyFile.MinimumPasswordLength)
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

        string privateKeyPath = dialog.FileName;
        string publicKeyPath = KeyFile.GetPublicKeyPath(privateKeyPath);
        string warning = UserInterface.GetReplaceWarning(privateKeyPath, publicKeyPath);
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
        catch (Exception exception) when (UserInterface.IsUserError(exception))
        {
            MessageBox.Show(this, exception.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor.Current = Cursors.Default;
        }
    }
}