using System;
using System.ComponentModel;
using System.IO;
using System.Security.Cryptography;
using System.Windows.Forms;
using AppCastSigner.Properties;

namespace AppCastSigner;

/// <summary>
///     Asks whether to sign an AppCast file, and loads the private key to sign it with.
/// </summary>
public partial class SignDialog : Form
{
    public SignDialog()
    {
        InitializeComponent();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string PrivateKeyPath
    {
        get => textBoxPrivateKey.Text;
        set => textBoxPrivateKey.Text = value;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Password
    {
        get => textBoxPassword.Text;
        set => textBoxPassword.Text = value;
    }

    /// <summary>
    ///     The private key when the user chose to sign, or null after Skip. The caller disposes it.
    /// </summary>
    public ECDsa Key { get; private set; }

    // Escape closes the dialog without Sign or Skip, so the caller cancels the whole action.
    protected override bool ProcessDialogKey(Keys keyData)
    {
        if (keyData == Keys.Escape)
        {
            Close();
            return true;
        }

        return base.ProcessDialogKey(keyData);
    }

    private void FieldTextChanged(object sender, EventArgs e)
    {
        errorProvider.SetError((Control) sender, string.Empty);
    }

    private void TextBoxPrivateKeyTextChanged(object sender, EventArgs e)
    {
        // A password error may be about the old key file, so it's cleared along with the key's own error.
        errorProvider.SetError(textBoxPrivateKey, string.Empty);
        errorProvider.SetError(textBoxPassword, string.Empty);
    }

    private void ButtonBrowseKeyClick(object sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog();
        dialog.Title = Resources.SelectPrivateKeyTitle;
        dialog.Filter = Resources.PrivateKeyOpenFilter;
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            textBoxPrivateKey.Text = dialog.FileName;
        }
    }

    private void ButtonNewKeyClick(object sender, EventArgs e)
    {
        using var form = new CreateKeyDialog();
        if (form.ShowDialog(this) == DialogResult.OK)
        {
            textBoxPrivateKey.Text = form.PrivateKeyPath;
            textBoxPassword.Text = form.Password;
        }
    }

    private void ButtonSignClick(object sender, EventArgs e)
    {
        if (TryLoadKey(out ECDsa key))
        {
            Key = key;
            DialogResult = DialogResult.Yes;
        }
    }

    private bool TryLoadKey(out ECDsa key)
    {
        key = null;
        if (string.IsNullOrWhiteSpace(textBoxPrivateKey.Text))
        {
            ShowError(Resources.NoPrivateKeyMessage, textBoxPrivateKey);
            return false;
        }

        // Decrypting the key takes a moment, as the password goes through 600,000 PBKDF2 iterations.
        Cursor.Current = Cursors.WaitCursor;
        try
        {
            key = KeyFile.Load(textBoxPrivateKey.Text.Trim(), textBoxPassword.Text);
            errorProvider.SetError(textBoxPrivateKey, string.Empty);
            errorProvider.SetError(textBoxPassword, string.Empty);
            return true;
        }
        catch (Exception exception) when (UserInterface.IsUserError(exception))
        {
            // KeyFile.Load throws InvalidDataException for a wrong password, and other exceptions if the file can't be read.
            ShowError(exception.Message, exception is InvalidDataException ? textBoxPassword : textBoxPrivateKey);
            return false;
        }
        finally
        {
            Cursor.Current = Cursors.Default;
        }
    }

    private void ShowError(string message, Control control)
    {
        errorProvider.SetError(control, message);
        control.Focus();
    }
}