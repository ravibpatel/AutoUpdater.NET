using System;
using System.Windows.Forms;

namespace AppCastSigner;

/// <summary>
///     Confirms that a file is signed and saved, and shows the public key to copy into the app.
/// </summary>
public partial class PublicKeyForm : Form
{
    public PublicKeyForm(string publicKey)
    {
        InitializeComponent();
        textBoxPublicKey.Text = publicKey;
    }

    private void ButtonCopyClick(object sender, EventArgs e)
    {
        // Clipboard managers and remote desktop sessions often hold the clipboard briefly, so the copy is retried.
        Clipboard.SetDataObject(textBoxPublicKey.Text, true, 10, 100);
        buttonCopy.Image = Properties.Resources.Copied;

        // Restarting the timer keeps the check mark for half a second after the last click.
        timerCopied.Stop();
        timerCopied.Start();
    }

    private void TimerCopiedTick(object sender, EventArgs e)
    {
        timerCopied.Stop();
        buttonCopy.Image = Properties.Resources.Copy;
    }
}
