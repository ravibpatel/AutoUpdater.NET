using System;
using System.IO;
using System.Security.Cryptography;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using AppCastSigner.Properties;

namespace AppCastSigner;

/// <summary>
///     Builds an AppCast XML file from the form and optionally signs it, or signs an existing AppCast file.
/// </summary>
public partial class MainForm : Form
{
    private string _filePath;

    private string _password;

    private string _privateKeyPath;

    public MainForm()
    {
        InitializeComponent();

        // Set here rather than in the designer, which would copy the icon into MainForm.resx.
        Icon = Resources.AppIcon;
        comboBoxMode.SelectedIndex = 0;
        comboBoxHashAlgorithm.SelectedItem = "SHA256";
        UpdateMandatoryControls();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        ToolStripButton button = keyData switch
        {
            Keys.Control | Keys.O => toolStripButtonOpen,
            Keys.Control | Keys.S => toolStripButtonSave,
            _ => null
        };

        if (button == null)
        {
            return base.ProcessCmdKey(ref msg, keyData);
        }

        button.PerformClick();
        return true;
    }

    private void FieldTextChanged(object sender, EventArgs e)
    {
        errorProvider.SetError((Control) sender, string.Empty);

        // A checksum loaded from a file belongs to that file's release, so it doesn't fit a new version. A new URL
        // often serves the same file, such as after switching to https, so the checksum stays.
        if (sender == textBoxVersion && textBoxUpdateFile.TextLength == 0)
        {
            textBoxChecksum.Clear();
        }
    }

    private async void ButtonBrowseUpdateFileClick(object sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog();
        dialog.Title = Resources.SelectUpdateFileTitle;
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            textBoxUpdateFile.Text = dialog.FileName;
            await UpdateChecksumAsync();
        }
    }

    private async void ComboBoxHashAlgorithmSelectedIndexChanged(object sender, EventArgs e)
    {
        if (textBoxUpdateFile.TextLength > 0)
        {
            await UpdateChecksumAsync();
        }
        else
        {
            // A checksum loaded from a file was made with its own algorithm, so it doesn't match the new one.
            textBoxChecksum.Clear();
        }
    }

    private void CheckBoxMandatoryCheckedChanged(object sender, EventArgs e)
    {
        UpdateMandatoryControls();

        // The minimum version is only checked while the update is required, so an old error no longer applies.
        errorProvider.SetError(textBoxMinimumVersion, string.Empty);
    }

    private void ToolStripButtonOpenClick(object sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog();
        dialog.Title = Resources.OpenAppCastTitle;
        dialog.Filter = Resources.XmlFileFilter;
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            LoadXml(dialog.FileName);
        }
        catch (Exception exception) when (IsUserError(exception))
        {
            ShowError(exception.Message, null);
        }
    }

    private void ToolStripButtonSaveClick(object sender, EventArgs e)
    {
        if (ValidateFields())
        {
            AppCastFile appCastFile = ReadFields();
            byte[] xml;
            try
            {
                xml = appCastFile.ToXml();
            }
            catch (ArgumentException exception)
            {
                // XmlWriter rejects control characters, which a pasted value can contain.
                ShowError(exception.Message, null);
                return;
            }

            if (AskToSign(out ECDsa key))
            {
                using (key)
                {
                    // Only apps that check signatures require a checksum, so an unsigned file can leave it out.
                    bool confirmed = key == null || appCastFile.HasChecksum() || AskToSignWithoutChecksum(appCastFile);
                    string path = confirmed ? GetSavePath() : null;
                    if (path != null && WriteFile(key, xml, path))
                    {
                        _filePath = path;
                        Text = $@"{path} - {Resources.AppName}";
                    }
                }
            }
        }
    }

    private void ToolStripButtonSignClick(object sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog();
        dialog.Title = Resources.SelectAppCastToSignTitle;
        dialog.Filter = Resources.AppCastFileFilter;
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        byte[] data;
        AppCastFile appCastFile;
        bool isXml;
        try
        {
            data = File.ReadAllBytes(dialog.FileName);
            appCastFile = AppCastFile.Parse(data, out isXml);

            // The form refuses to save these values, so a file signed as it is gets the same checks.
            appCastFile?.Validate();
        }
        catch (Exception exception) when (IsUserError(exception))
        {
            ShowError(exception.Message, null);
            return;
        }

        // Apps without AutoUpdater.PublicKey pass the signature line to their own parser, and only XML allows it.
        if (!isXml &&
            MessageBox.Show(this, Resources.SignNotXmlMessage, Resources.AppName,
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
        {
            return;
        }

        // Skip leaves the file as it is.
        if (AskToSign(out ECDsa key) && key != null)
        {
            using (key)
            {
                // Only an AppCast file's checksum can be read here. JSON and other XML go to the app's own parser.
                if (appCastFile == null || appCastFile.HasChecksum() || AskToSignWithoutChecksum(appCastFile))
                {
                    WriteFile(key, data, dialog.FileName);
                }
            }
        }
    }

    // Returns false when the user closes the dialog. The key is null when the user skips signing.
    private bool AskToSign(out ECDsa key)
    {
        using var form = new SignForm();
        form.PrivateKeyPath = _privateKeyPath;
        form.Password = _password;
        DialogResult result = form.ShowDialog(this);

        // The key fields are remembered, so the next file can be signed without entering them again.
        _privateKeyPath = form.PrivateKeyPath;
        _password = form.Password;
        key = form.Key;
        return result is DialogResult.Yes or DialogResult.No;
    }

    // Returns the open file if the user agrees to overwrite it, otherwise a path from the save dialog, or null.
    private string GetSavePath()
    {
        DialogResult overwrite = _filePath == null
            ? DialogResult.No
            : MessageBox.Show(this,
                string.Format(Resources.OverwriteFileMessage, Path.GetFileName(_filePath)),
                Resources.AppName, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);

        if (overwrite == DialogResult.Yes)
        {
            return _filePath;
        }

        if (overwrite == DialogResult.Cancel)
        {
            return null;
        }

        using var dialog = new SaveFileDialog();
        dialog.Title = Resources.SaveAppCastTitle;
        dialog.Filter = Resources.XmlFileFilter;
        dialog.DefaultExt = "xml";
        dialog.InitialDirectory = Path.GetDirectoryName(_filePath) ?? "";
        dialog.FileName = Path.GetFileName(_filePath) ?? "AppCast.xml";
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    private bool WriteFile(ECDsa key, byte[] data, string path)
    {
        try
        {
            File.WriteAllBytes(path, key == null ? data : KeyFile.Sign(data, key));
        }
        catch (Exception exception) when (IsUserError(exception))
        {
            ShowError(exception.Message, null);
            return false;
        }

        if (key == null)
        {
            MessageBox.Show(this, string.Format(Resources.SavedUnsignedMessage, Path.GetFileName(path)),
                Resources.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        else
        {
            using var form = new PublicKeyForm(KeyFile.GetPublicKey(key));
            form.ShowDialog(this);
        }

        return true;
    }

    private async Task UpdateChecksumAsync()
    {
        string path = textBoxUpdateFile.Text;
        var algorithm = (string) comboBoxHashAlgorithm.SelectedItem;
        textBoxChecksum.Clear();
        EnableFileButtons(false);
        try
        {
            textBoxChecksum.Text = await Task.Run(() => ComputeChecksum(path, algorithm));
        }
        catch (Exception exception) when (IsUserError(exception))
        {
            textBoxUpdateFile.Clear();
            ShowError(exception.Message, textBoxUpdateFile);
        }
        finally
        {
            EnableFileButtons(true);
        }
    }

    private void LoadXml(string path)
    {
        // Load throws before any field changes, so a file the form can't show leaves the form as it was.
        AppCastFile appCastFile = AppCastFile.Load(path);

        // Errors from the previous file, such as an update file that couldn't be read, don't apply to this one.
        errorProvider.Clear();

        textBoxVersion.Text = appCastFile.CurrentVersion?.Trim() ?? "";
        textBoxDownloadUrl.Text = appCastFile.DownloadUrl?.Trim() ?? "";
        textBoxChangelogUrl.Text = appCastFile.ChangelogUrl?.Trim() ?? "";
        textBoxExecutable.Text = appCastFile.ExecutablePath?.Trim() ?? "";
        textBoxInstallerArgs.Text = appCastFile.InstallerArgs?.Trim() ?? "";

        checkBoxMandatory.Checked = appCastFile.Mandatory.Value;
        comboBoxMode.SelectedIndex = (int) appCastFile.Mandatory.UpdateMode;
        textBoxMinimumVersion.Text = appCastFile.Mandatory.MinimumVersion;

        string algorithm = appCastFile.CheckSum?.GetAlgorithm();
        bool supported = algorithm != null && comboBoxHashAlgorithm.Items.Contains(algorithm);
        textBoxUpdateFile.Clear();
        textBoxChecksum.Clear();
        if (supported)
        {
            // Selecting the algorithm clears the checksum box, so the checksum is set after it.
            comboBoxHashAlgorithm.SelectedItem = algorithm;
            textBoxChecksum.Text = appCastFile.CheckSum.Value?.Trim() ?? "";
        }

        errorProvider.SetError(textBoxChecksum, algorithm == null || supported
            ? string.Empty
            : Resources.UnsupportedChecksumAlgorithmMessage);

        _filePath = path;
        Text = $@"{path} - {Resources.AppName}";
    }

    private AppCastFile ReadFields()
    {
        // The mode and minimum version only apply to a required update.
        bool mandatory = checkBoxMandatory.Checked;
        return new AppCastFile
        {
            CurrentVersion = textBoxVersion.Text.Trim(),
            DownloadUrl = textBoxDownloadUrl.Text.Trim(),
            ChangelogUrl = GetOptionalText(textBoxChangelogUrl),
            Mandatory = new Mandatory
            {
                Value = mandatory,
                UpdateMode = mandatory ? (Mode) comboBoxMode.SelectedIndex : Mode.Normal,
                MinimumVersion = mandatory ? GetOptionalText(textBoxMinimumVersion) : null
            },
            ExecutablePath = GetOptionalText(textBoxExecutable),
            InstallerArgs = GetOptionalText(textBoxInstallerArgs),
            CheckSum = textBoxChecksum.TextLength > 0
                ? new CheckSum
                {
                    Value = textBoxChecksum.Text,
                    HashingAlgorithm = (string) comboBoxHashAlgorithm.SelectedItem
                }
                : null
        };
    }

    private bool ValidateFields()
    {
        // ReadFields leaves out the minimum version unless the update is required.
        string minimumVersion = checkBoxMandatory.Checked ? textBoxMinimumVersion.Text.Trim() : string.Empty;
        (bool Valid, string Message, Control Control)[] checks =
        [
            (
                Version.TryParse(textBoxVersion.Text.Trim(), out _),
                Resources.InvalidVersionMessage,
                textBoxVersion
            ),
            (
                AppCastFile.IsUrl(textBoxDownloadUrl.Text),
                Resources.InvalidDownloadUrlMessage,
                textBoxDownloadUrl
            ),
            (
                textBoxChangelogUrl.Text.Trim().Length == 0 || AppCastFile.IsUrl(textBoxChangelogUrl.Text),
                Resources.InvalidChangelogUrlMessage,
                textBoxChangelogUrl
            ),
            (
                minimumVersion.Length == 0 || Version.TryParse(minimumVersion, out _),
                Resources.InvalidMinimumVersionMessage,
                textBoxMinimumVersion
            ),
            (
                AppCastFile.IsInsideInstallationFolder(textBoxExecutable.Text),
                Resources.InvalidExecutableMessage,
                textBoxExecutable
            ),
            // The box is read-only, so only a checksum loaded from a file can be invalid.
            (
                textBoxChecksum.TextLength == 0 ||
                AppCastFile.IsChecksum(textBoxChecksum.Text, (string) comboBoxHashAlgorithm.SelectedItem),
                string.Format(Resources.InvalidChecksumMessage, comboBoxHashAlgorithm.SelectedItem),
                textBoxChecksum
            )
        ];

        Control firstInvalid = null;
        foreach ((bool valid, string message, Control control) in checks)
        {
            errorProvider.SetError(control, valid ? string.Empty : message);
            firstInvalid ??= valid ? null : control;
        }

        if (firstInvalid == null)
        {
            return true;
        }

        ShowError(errorProvider.GetError(firstInvalid), firstInvalid);
        return false;
    }

    // Signed apps that open the download page accept a file without a checksum, so the user may still save it.
    private bool AskToSignWithoutChecksum(AppCastFile appCastFile)
    {
        string message = appCastFile.Mandatory.Value && appCastFile.Mandatory.UpdateMode == Mode.ForcedDownload
            ? Resources.MissingChecksumForcedDownloadMessage
            : Resources.MissingChecksumMessage;

        return MessageBox.Show(this, string.Format(Resources.SaveAnywayMessage, message), Resources.AppName,
            MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }

    private void UpdateMandatoryControls()
    {
        bool mandatory = checkBoxMandatory.Checked;
        labelMode.Enabled = comboBoxMode.Enabled = mandatory;
        labelMinimumVersion.Enabled = textBoxMinimumVersion.Enabled = mandatory;
    }

    private void EnableFileButtons(bool enabled)
    {
        UseWaitCursor = !enabled;
        buttonBrowseUpdateFile.Enabled = comboBoxHashAlgorithm.Enabled = enabled;
        toolStripButtonOpen.Enabled = toolStripButtonSave.Enabled = enabled;
    }

    private void ShowError(string message, Control control)
    {
        if (control == null)
        {
            MessageBox.Show(this, message, Resources.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        errorProvider.SetError(control, message);
        control.Focus();
    }

    private static string ComputeChecksum(string path, string algorithm)
    {
        using FileStream stream = File.OpenRead(path);
        byte[] hash = algorithm switch
        {
            "MD5" => MD5.HashData(stream),
            "SHA1" => SHA1.HashData(stream),
            "SHA256" => SHA256.HashData(stream),
            "SHA384" => SHA384.HashData(stream),
            "SHA512" => SHA512.HashData(stream),
            _ => throw new ArgumentOutOfRangeException(nameof(algorithm), algorithm, null)
        };
        return Convert.ToHexStringLower(hash);
    }

    // XmlSerializer leaves out null values, so an empty box leaves out its element.
    private static string GetOptionalText(TextBox textBox)
    {
        string text = textBox.Text.Trim();
        return text.Length > 0 ? text : null;
    }

    internal static bool IsUserError(Exception exception)
    {
        return exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException
            or InvalidDataException or XmlException or CryptographicException;
    }
}