using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using AppCastSigner.Properties;

namespace AppCastSigner;

/// <summary>
///     Confirms that a file is signed and saved, and shows the public key to copy into the app.
/// </summary>
public partial class PublicKeyDialog : Form
{
    public PublicKeyDialog(string publicKey)
    {
        InitializeComponent();
        textBoxPublicKey.Text = publicKey;
    }

    private void ButtonCopyClick(object sender, EventArgs e)
    {
        try
        {
            Clipboard.SetText(textBoxPublicKey.Text);
        }
        catch (ExternalException)
        {
            // SetText already retries for about a second, so another program is holding the clipboard.
            MessageBox.Show(this, Resources.ClipboardInUseMessage, Text, MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        buttonCopy.Image = Resources.Copied;

        // Restarting the timer keeps the check mark for half a second after the last click.
        timerCopied.Stop();
        timerCopied.Start();
    }

    private void TimerCopiedTick(object sender, EventArgs e)
    {
        timerCopied.Stop();
        buttonCopy.Image = Resources.Copy;
    }
}