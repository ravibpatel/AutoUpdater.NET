using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Linq;

namespace AppCastSigner;

/// <summary>
///     Builds an AppCast XML file from the form and optionally signs it, or signs an existing AppCast file.
/// </summary>
public partial class MainForm : Form
{
    private const string AppName = "AppCast Signer";

    private const string XmlFilter = "XML files (*.xml)|*.xml|All files (*.*)|*.*";

    private const string AppCastFilter = "AppCast files (*.xml;*.json)|*.xml;*.json|All files (*.*)|*.*";

    private string filePath;

    private string privateKeyPath;

    private string password;

    public MainForm()
    {
        InitializeComponent();

        // Set here rather than in the designer, which would copy the icon into MainForm.resx.
        Icon = Properties.Resources.AppIcon;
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
        errorProvider.SetError((Control)sender, string.Empty);

        // A checksum loaded from a file belongs to that file's release, so it doesn't fit a new version or URL.
        if ((sender == textBoxVersion || sender == textBoxDownloadUrl) && textBoxUpdateFile.TextLength == 0)
        {
            textBoxChecksum.Clear();
        }
    }

    private async void ButtonBrowseUpdateFileClick(object sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog { Title = "Select the update file" };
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
        using var dialog = new OpenFileDialog { Title = "Open an AppCast file", Filter = XmlFilter };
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
        if (ValidateFields() && AskToSign(out ECDsa key))
        {
            using (key)
            {
                // Only apps that set AutoUpdater.PublicKey require a checksum, and they only accept signed files.
                byte[] xml = BuildXml();
                bool confirmed = key == null || ConfirmChecksumProblem(GetChecksumProblem(xml));
                string path = confirmed ? GetSavePath() : null;
                if (path != null && WriteFile(key, xml, path))
                {
                    filePath = path;
                    Text = $"{path} - {AppName}";
                }
            }
        }
    }

    private void ToolStripButtonSignClick(object sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog { Title = "Select the AppCast file to sign", Filter = AppCastFilter };
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        byte[] data;
        try
        {
            data = File.ReadAllBytes(dialog.FileName);
        }
        catch (Exception exception) when (IsUserError(exception))
        {
            ShowError(exception.Message, null);
            return;
        }

        // AutoUpdater.NET reads signed files as UTF-8 and ignores the XML encoding declaration. It wouldn't find the
        // signature in a UTF-16 file, and would garble the non-ASCII text of a file in another encoding.
        try
        {
            _ = new UTF8Encoding(false, true).GetCharCount(data);
        }
        catch (DecoderFallbackException)
        {
            ShowError("Save the file as UTF-8 first, as AutoUpdater.NET reads signed files as UTF-8.", null);
            return;
        }

        // Skip leaves the file as it is.
        if (AskToSign(out ECDsa key) && key != null)
        {
            using (key)
            {
                if (ConfirmChecksumProblem(GetChecksumProblem(data)))
                {
                    WriteFile(key, data, dialog.FileName);
                }
            }
        }
    }

    // Returns false when the user closes the dialog. The key is null when the user skips signing.
    private bool AskToSign(out ECDsa key)
    {
        using var form = new SignForm { PrivateKeyPath = privateKeyPath, Password = password };
        DialogResult result = form.ShowDialog(this);

        // The key fields are remembered, so the next file can be signed without entering them again.
        privateKeyPath = form.PrivateKeyPath;
        password = form.Password;
        key = form.Key;
        return result is DialogResult.Yes or DialogResult.No;
    }

    // Returns the open file if the user agrees to overwrite it, otherwise a path from the save dialog, or null.
    private string GetSavePath()
    {
        DialogResult overwrite = filePath == null
            ? DialogResult.No
            : MessageBox.Show(this,
                $"Do you want to overwrite {Path.GetFileName(filePath)}?\n\nChoose No to save it as a different file.",
                AppName, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);

        if (overwrite == DialogResult.Yes)
        {
            return filePath;
        }

        if (overwrite == DialogResult.Cancel)
        {
            return null;
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Save the AppCast file", Filter = XmlFilter, DefaultExt = "xml",
            InitialDirectory = Path.GetDirectoryName(filePath), FileName = Path.GetFileName(filePath) ?? "AppCast.xml"
        };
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
            MessageBox.Show(this, $"Saved {Path.GetFileName(path)} without a signature.", AppName,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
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
        var algorithm = (string)comboBoxHashAlgorithm.SelectedItem;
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
        // The signature line is removed first, as it isn't part of the update information.
        byte[] content = KeyFile.RemoveSignature(File.ReadAllBytes(path));
        XElement item;
        using (var stream = new MemoryStream(content))
        {
            item = XDocument.Load(stream).Root;
        }

        if (item?.Name != "item")
        {
            throw new XmlException("The file isn't an AppCast file, as its root element isn't <item>.");
        }

        textBoxVersion.Text = GetText(item, "version");
        textBoxDownloadUrl.Text = GetText(item, "url");
        textBoxChangelogUrl.Text = GetText(item, "changelog");
        textBoxExecutable.Text = GetText(item, "executable");
        textBoxInstallerArgs.Text = GetText(item, "args");

        XElement mandatory = item.Element("mandatory");
        checkBoxMandatory.Checked = mandatory?.Value.Trim() is "true" or "1";
        comboBoxMode.SelectedIndex = (string)mandatory?.Attribute("mode") switch { "1" => 1, "2" => 2, _ => 0 };
        textBoxMinimumVersion.Text = (string)mandatory?.Attribute("minVersion") ?? string.Empty;

        XElement checksum = item.Element("checksum");
        var algorithm = (string)checksum?.Attribute("algorithm");
        if (string.IsNullOrEmpty(algorithm))
        {
            // AutoUpdater.NET picks the algorithm of a checksum without one from its length, in the same way.
            algorithm = (checksum?.Value.Trim().Length ?? 0) switch
            {
                32 => "MD5",
                40 => "SHA1",
                96 => "SHA384",
                128 => "SHA512",
                _ => "SHA256"
            };
        }

        bool supported = checksum != null && comboBoxHashAlgorithm.Items.Contains(algorithm);
        textBoxUpdateFile.Clear();
        textBoxChecksum.Clear();
        if (supported)
        {
            // Selecting the algorithm clears the checksum box, so the checksum is set after it.
            comboBoxHashAlgorithm.SelectedItem = algorithm;
            textBoxChecksum.Text = checksum.Value.Trim();
        }

        errorProvider.SetError(textBoxChecksum, checksum == null || supported
            ? string.Empty
            : "The file's checksum algorithm isn't supported. Select the update file to compute a new checksum.");

        filePath = path;
        Text = $"{path} - {AppName}";
    }

    private byte[] BuildXml()
    {
        var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true };
        using var stream = new MemoryStream();
        using (XmlWriter writer = XmlWriter.Create(stream, settings))
        {
            writer.WriteStartDocument();
            writer.WriteStartElement("item");
            writer.WriteElementString("version", textBoxVersion.Text.Trim());
            writer.WriteElementString("url", textBoxDownloadUrl.Text.Trim());
            WriteOptionalElement(writer, "changelog", textBoxChangelogUrl.Text);

            writer.WriteStartElement("mandatory");
            if (checkBoxMandatory.Checked)
            {
                if (comboBoxMode.SelectedIndex > 0)
                {
                    writer.WriteAttributeString("mode", comboBoxMode.SelectedIndex.ToString(CultureInfo.InvariantCulture));
                }

                if (textBoxMinimumVersion.Text.Trim().Length > 0)
                {
                    writer.WriteAttributeString("minVersion", textBoxMinimumVersion.Text.Trim());
                }
            }

            writer.WriteString(checkBoxMandatory.Checked ? "true" : "false");
            writer.WriteEndElement();

            WriteOptionalElement(writer, "executable", textBoxExecutable.Text);
            WriteOptionalElement(writer, "args", textBoxInstallerArgs.Text);

            if (textBoxChecksum.TextLength > 0)
            {
                writer.WriteStartElement("checksum");
                writer.WriteAttributeString("algorithm", (string)comboBoxHashAlgorithm.SelectedItem);
                writer.WriteString(textBoxChecksum.Text);
                writer.WriteEndElement();
            }

            writer.WriteEndElement();
            writer.WriteEndDocument();
        }

        return stream.ToArray();
    }

    private bool ValidateFields()
    {
        // BuildXml ignores the minimum version unless the update is required.
        string minimumVersion = checkBoxMandatory.Checked ? textBoxMinimumVersion.Text.Trim() : string.Empty;
        (bool Valid, string Message, Control Control)[] checks =
        [
            (Version.TryParse(textBoxVersion.Text.Trim(), out _),
                "Enter the version as numbers separated by dots, such as 2.0.0.0.", textBoxVersion),
            (IsUrl(textBoxDownloadUrl.Text), "Enter the URL of the update file.", textBoxDownloadUrl),
            (textBoxChangelogUrl.Text.Trim().Length == 0 || IsUrl(textBoxChangelogUrl.Text),
                "The changelog URL isn't valid.", textBoxChangelogUrl),
            (minimumVersion.Length == 0 || Version.TryParse(minimumVersion, out _),
                "Enter the minimum version as numbers separated by dots, such as 1.2.0.0.", textBoxMinimumVersion),
            (IsInsideInstallationFolder(textBoxExecutable.Text.Trim()),
                @"The executable must be a path inside the installation folder, such as bin\MyApp.exe.",
                textBoxExecutable)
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

    private bool ConfirmChecksumProblem(string problem)
    {
        return problem == null ||
               MessageBox.Show(this, $"{problem}\n\nDo you want to save it anyway?", AppName, MessageBoxButtons.YesNo,
                   MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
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
            MessageBox.Show(this, message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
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

    // Returns why apps that set AutoUpdater.PublicKey would reject the file for its missing checksum, or null. A JSON
    // file is read by the app's own ParseUpdateInfoEvent handler, so only an AppCast XML file can be checked.
    private static string GetChecksumProblem(byte[] data)
    {
        XElement item;
        try
        {
            using var stream = new MemoryStream(KeyFile.RemoveSignature(data));
            item = XDocument.Load(stream).Root;
        }
        catch (XmlException)
        {
            return null;
        }

        if (item?.Name != "item")
        {
            return null;
        }

        if (GetText(item, "checksum").Length > 0)
        {
            return null;
        }

        XElement mandatory = item.Element("mandatory");
        bool forcedDownload = (mandatory?.Value.Trim() is "true" or "1") && (string)mandatory.Attribute("mode") == "2";
        return forcedDownload
            ? "The XML file has no checksum. Apps that set AutoUpdater.PublicKey reject this mandatory update, as " +
              "the forced download mode always downloads the update."
            : "The XML file has no checksum. Apps that set AutoUpdater.PublicKey reject it unless they open the " +
              "download page instead of downloading the update.";
    }

    private static string GetText(XElement item, string name)
    {
        return item.Element(name)?.Value.Trim() ?? string.Empty;
    }

    private static void WriteOptionalElement(XmlWriter writer, string name, string value)
    {
        if (value.Trim().Length > 0)
        {
            writer.WriteElementString(name, value.Trim());
        }
    }

    // Matches how AutoUpdater.NET reads URLs: absolute, or relative to the AppCast file's URL.
    private static bool IsUrl(string text)
    {
        string url = text.Trim();
        return Uri.TryCreate(url, UriKind.Absolute, out _) ||
               (url.Length > 0 && Uri.IsWellFormedUriString(url, UriKind.Relative));
    }

    // ZipExtractor only launches executables inside the installation folder, using the same check.
    private static bool IsInsideInstallationFolder(string path)
    {
        if (path.Length == 0)
        {
            return true;
        }

        if (Path.IsPathRooted(path))
        {
            return false;
        }

        string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(Path.Combine(root, path)).StartsWith(root, StringComparison.Ordinal);
    }

    internal static bool IsUserError(Exception exception)
    {
        return exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException
            or InvalidDataException or XmlException or CryptographicException;
    }
}
