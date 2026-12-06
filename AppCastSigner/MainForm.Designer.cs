namespace AppCastSigner
{
    partial class MainForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            tableLayoutPanelUpdate = new System.Windows.Forms.TableLayoutPanel();
            labelVersion = new RequiredLabel();
            textBoxVersion = new System.Windows.Forms.TextBox();
            labelDownloadUrl = new RequiredLabel();
            textBoxDownloadUrl = new System.Windows.Forms.TextBox();
            labelUpdateFile = new System.Windows.Forms.Label();
            textBoxUpdateFile = new System.Windows.Forms.TextBox();
            buttonBrowseUpdateFile = new System.Windows.Forms.Button();
            labelChecksum = new System.Windows.Forms.Label();
            textBoxChecksum = new System.Windows.Forms.TextBox();
            comboBoxHashAlgorithm = new System.Windows.Forms.ComboBox();
            labelChangelogUrl = new System.Windows.Forms.Label();
            textBoxChangelogUrl = new System.Windows.Forms.TextBox();
            labelMandatory = new System.Windows.Forms.Label();
            flowLayoutPanelMandatory = new System.Windows.Forms.FlowLayoutPanel();
            checkBoxMandatory = new System.Windows.Forms.CheckBox();
            labelMode = new System.Windows.Forms.Label();
            comboBoxMode = new System.Windows.Forms.ComboBox();
            labelMinimumVersion = new System.Windows.Forms.Label();
            textBoxMinimumVersion = new System.Windows.Forms.TextBox();
            labelExecutable = new System.Windows.Forms.Label();
            textBoxExecutable = new System.Windows.Forms.TextBox();
            labelInstallerArgs = new System.Windows.Forms.Label();
            textBoxInstallerArgs = new System.Windows.Forms.TextBox();
            toolStrip = new System.Windows.Forms.ToolStrip();
            toolStripButtonOpen = new System.Windows.Forms.ToolStripButton();
            toolStripButtonSave = new System.Windows.Forms.ToolStripButton();
            toolStripButtonSign = new System.Windows.Forms.ToolStripButton();
            errorProvider = new System.Windows.Forms.ErrorProvider(components);
            tableLayoutPanelUpdate.SuspendLayout();
            flowLayoutPanelMandatory.SuspendLayout();
            toolStrip.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)errorProvider).BeginInit();
            SuspendLayout();
            // 
            // tableLayoutPanelUpdate
            // 
            tableLayoutPanelUpdate.ColumnCount = 3;
            tableLayoutPanelUpdate.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            tableLayoutPanelUpdate.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            tableLayoutPanelUpdate.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            tableLayoutPanelUpdate.Controls.Add(labelVersion, 0, 0);
            tableLayoutPanelUpdate.Controls.Add(textBoxVersion, 1, 0);
            tableLayoutPanelUpdate.Controls.Add(labelDownloadUrl, 0, 1);
            tableLayoutPanelUpdate.Controls.Add(textBoxDownloadUrl, 1, 1);
            tableLayoutPanelUpdate.Controls.Add(labelUpdateFile, 0, 2);
            tableLayoutPanelUpdate.Controls.Add(textBoxUpdateFile, 1, 2);
            tableLayoutPanelUpdate.Controls.Add(buttonBrowseUpdateFile, 2, 2);
            tableLayoutPanelUpdate.Controls.Add(labelChecksum, 0, 3);
            tableLayoutPanelUpdate.Controls.Add(textBoxChecksum, 1, 3);
            tableLayoutPanelUpdate.Controls.Add(comboBoxHashAlgorithm, 2, 3);
            tableLayoutPanelUpdate.Controls.Add(labelChangelogUrl, 0, 4);
            tableLayoutPanelUpdate.Controls.Add(textBoxChangelogUrl, 1, 4);
            tableLayoutPanelUpdate.Controls.Add(labelMandatory, 0, 5);
            tableLayoutPanelUpdate.Controls.Add(flowLayoutPanelMandatory, 1, 5);
            tableLayoutPanelUpdate.Controls.Add(labelExecutable, 0, 6);
            tableLayoutPanelUpdate.Controls.Add(textBoxExecutable, 1, 6);
            tableLayoutPanelUpdate.Controls.Add(labelInstallerArgs, 0, 7);
            tableLayoutPanelUpdate.Controls.Add(textBoxInstallerArgs, 1, 7);
            tableLayoutPanelUpdate.Dock = System.Windows.Forms.DockStyle.Fill;
            tableLayoutPanelUpdate.Location = new System.Drawing.Point(0, 39);
            tableLayoutPanelUpdate.Name = "tableLayoutPanelUpdate";
            tableLayoutPanelUpdate.Padding = new System.Windows.Forms.Padding(9, 9, 25, 9);
            tableLayoutPanelUpdate.RowCount = 8;
            tableLayoutPanelUpdate.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 12.5F));
            tableLayoutPanelUpdate.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 12.5F));
            tableLayoutPanelUpdate.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 12.5F));
            tableLayoutPanelUpdate.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 12.5F));
            tableLayoutPanelUpdate.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 12.5F));
            tableLayoutPanelUpdate.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 12.5F));
            tableLayoutPanelUpdate.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 12.5F));
            tableLayoutPanelUpdate.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 12.5F));
            tableLayoutPanelUpdate.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 20F));
            tableLayoutPanelUpdate.Size = new System.Drawing.Size(734, 262);
            tableLayoutPanelUpdate.TabIndex = 0;
            // 
            // labelVersion
            // 
            labelVersion.AutoSize = true;
            labelVersion.Dock = System.Windows.Forms.DockStyle.Fill;
            labelVersion.Location = new System.Drawing.Point(12, 14);
            labelVersion.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            labelVersion.Name = "labelVersion";
            labelVersion.Size = new System.Drawing.Size(111, 20);
            labelVersion.TabIndex = 0;
            labelVersion.Text = "&Version:";
            // 
            // textBoxVersion
            // 
            textBoxVersion.AccessibleDescription = "Required";
            tableLayoutPanelUpdate.SetColumnSpan(textBoxVersion, 2);
            textBoxVersion.Dock = System.Windows.Forms.DockStyle.Fill;
            errorProvider.SetIconPadding(textBoxVersion, 2);
            textBoxVersion.Location = new System.Drawing.Point(129, 12);
            textBoxVersion.Name = "textBoxVersion";
            textBoxVersion.PlaceholderText = "2.0.0.0";
            textBoxVersion.Size = new System.Drawing.Size(577, 23);
            textBoxVersion.TabIndex = 1;
            textBoxVersion.TextChanged += FieldTextChanged;
            // 
            // labelDownloadUrl
            // 
            labelDownloadUrl.AutoSize = true;
            labelDownloadUrl.Dock = System.Windows.Forms.DockStyle.Fill;
            labelDownloadUrl.Location = new System.Drawing.Point(12, 44);
            labelDownloadUrl.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            labelDownloadUrl.Name = "labelDownloadUrl";
            labelDownloadUrl.Size = new System.Drawing.Size(111, 20);
            labelDownloadUrl.TabIndex = 2;
            labelDownloadUrl.Text = "&Download URL:";
            // 
            // textBoxDownloadUrl
            // 
            textBoxDownloadUrl.AccessibleDescription = "Required";
            tableLayoutPanelUpdate.SetColumnSpan(textBoxDownloadUrl, 2);
            textBoxDownloadUrl.Dock = System.Windows.Forms.DockStyle.Fill;
            errorProvider.SetIconPadding(textBoxDownloadUrl, 2);
            textBoxDownloadUrl.Location = new System.Drawing.Point(129, 42);
            textBoxDownloadUrl.Name = "textBoxDownloadUrl";
            textBoxDownloadUrl.PlaceholderText = "https://example.com/downloads/MyApp-2.0.0.0.zip";
            textBoxDownloadUrl.Size = new System.Drawing.Size(577, 23);
            textBoxDownloadUrl.TabIndex = 3;
            textBoxDownloadUrl.TextChanged += FieldTextChanged;
            // 
            // labelUpdateFile
            // 
            labelUpdateFile.AutoSize = true;
            labelUpdateFile.Dock = System.Windows.Forms.DockStyle.Fill;
            labelUpdateFile.Location = new System.Drawing.Point(12, 74);
            labelUpdateFile.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            labelUpdateFile.Name = "labelUpdateFile";
            labelUpdateFile.Size = new System.Drawing.Size(111, 20);
            labelUpdateFile.TabIndex = 4;
            labelUpdateFile.Text = "Update &file:";
            // 
            // textBoxUpdateFile
            // 
            textBoxUpdateFile.Dock = System.Windows.Forms.DockStyle.Fill;
            errorProvider.SetIconPadding(textBoxUpdateFile, 2);
            textBoxUpdateFile.Location = new System.Drawing.Point(129, 72);
            textBoxUpdateFile.Margin = new System.Windows.Forms.Padding(3, 3, 21, 3);
            textBoxUpdateFile.Name = "textBoxUpdateFile";
            textBoxUpdateFile.PlaceholderText = "The file at the download URL, to compute its checksum";
            textBoxUpdateFile.ReadOnly = true;
            textBoxUpdateFile.Size = new System.Drawing.Size(463, 23);
            textBoxUpdateFile.TabIndex = 5;
            textBoxUpdateFile.TextChanged += FieldTextChanged;
            // 
            // buttonBrowseUpdateFile
            // 
            buttonBrowseUpdateFile.AutoSize = true;
            buttonBrowseUpdateFile.Dock = System.Windows.Forms.DockStyle.Fill;
            buttonBrowseUpdateFile.Image = Properties.Resources.Browse;
            buttonBrowseUpdateFile.Location = new System.Drawing.Point(616, 72);
            buttonBrowseUpdateFile.MaximumSize = new System.Drawing.Size(0, 23);
            buttonBrowseUpdateFile.MinimumSize = new System.Drawing.Size(75, 0);
            buttonBrowseUpdateFile.Name = "buttonBrowseUpdateFile";
            buttonBrowseUpdateFile.Size = new System.Drawing.Size(90, 23);
            buttonBrowseUpdateFile.TabIndex = 6;
            buttonBrowseUpdateFile.Text = "B&rowse...";
            buttonBrowseUpdateFile.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
            buttonBrowseUpdateFile.UseVisualStyleBackColor = true;
            buttonBrowseUpdateFile.Click += ButtonBrowseUpdateFileClick;
            // 
            // labelChecksum
            // 
            labelChecksum.AutoSize = true;
            labelChecksum.Dock = System.Windows.Forms.DockStyle.Fill;
            labelChecksum.Location = new System.Drawing.Point(12, 104);
            labelChecksum.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            labelChecksum.Name = "labelChecksum";
            labelChecksum.Size = new System.Drawing.Size(111, 20);
            labelChecksum.TabIndex = 7;
            labelChecksum.Text = "Checksum:";
            // 
            // textBoxChecksum
            // 
            textBoxChecksum.Dock = System.Windows.Forms.DockStyle.Fill;
            errorProvider.SetIconPadding(textBoxChecksum, 2);
            textBoxChecksum.Location = new System.Drawing.Point(129, 102);
            textBoxChecksum.Margin = new System.Windows.Forms.Padding(3, 3, 21, 3);
            textBoxChecksum.Name = "textBoxChecksum";
            textBoxChecksum.ReadOnly = true;
            textBoxChecksum.Size = new System.Drawing.Size(463, 23);
            textBoxChecksum.TabIndex = 8;
            textBoxChecksum.TextChanged += FieldTextChanged;
            // 
            // comboBoxHashAlgorithm
            // 
            comboBoxHashAlgorithm.Dock = System.Windows.Forms.DockStyle.Fill;
            comboBoxHashAlgorithm.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            comboBoxHashAlgorithm.FormattingEnabled = true;
            comboBoxHashAlgorithm.Items.AddRange(new object[] { "MD5", "SHA1", "SHA256", "SHA384", "SHA512" });
            comboBoxHashAlgorithm.Location = new System.Drawing.Point(616, 102);
            comboBoxHashAlgorithm.Name = "comboBoxHashAlgorithm";
            comboBoxHashAlgorithm.Size = new System.Drawing.Size(90, 23);
            comboBoxHashAlgorithm.TabIndex = 9;
            comboBoxHashAlgorithm.SelectedIndexChanged += ComboBoxHashAlgorithmSelectedIndexChanged;
            // 
            // labelChangelogUrl
            // 
            labelChangelogUrl.AutoSize = true;
            labelChangelogUrl.Dock = System.Windows.Forms.DockStyle.Fill;
            labelChangelogUrl.Location = new System.Drawing.Point(12, 134);
            labelChangelogUrl.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            labelChangelogUrl.Name = "labelChangelogUrl";
            labelChangelogUrl.Size = new System.Drawing.Size(111, 20);
            labelChangelogUrl.TabIndex = 10;
            labelChangelogUrl.Text = "C&hangelog URL:";
            // 
            // textBoxChangelogUrl
            // 
            tableLayoutPanelUpdate.SetColumnSpan(textBoxChangelogUrl, 2);
            textBoxChangelogUrl.Dock = System.Windows.Forms.DockStyle.Fill;
            errorProvider.SetIconPadding(textBoxChangelogUrl, 2);
            textBoxChangelogUrl.Location = new System.Drawing.Point(129, 132);
            textBoxChangelogUrl.Name = "textBoxChangelogUrl";
            textBoxChangelogUrl.PlaceholderText = "https://example.com/changelog.html";
            textBoxChangelogUrl.Size = new System.Drawing.Size(577, 23);
            textBoxChangelogUrl.TabIndex = 11;
            textBoxChangelogUrl.TextChanged += FieldTextChanged;
            // 
            // labelMandatory
            // 
            labelMandatory.AutoSize = true;
            labelMandatory.Dock = System.Windows.Forms.DockStyle.Fill;
            labelMandatory.Location = new System.Drawing.Point(12, 164);
            labelMandatory.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            labelMandatory.Name = "labelMandatory";
            labelMandatory.Size = new System.Drawing.Size(111, 20);
            labelMandatory.TabIndex = 12;
            labelMandatory.Text = "Mandatory:";
            // 
            // flowLayoutPanelMandatory
            // 
            flowLayoutPanelMandatory.AutoSize = true;
            flowLayoutPanelMandatory.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            tableLayoutPanelUpdate.SetColumnSpan(flowLayoutPanelMandatory, 2);
            flowLayoutPanelMandatory.Controls.Add(checkBoxMandatory);
            flowLayoutPanelMandatory.Controls.Add(labelMode);
            flowLayoutPanelMandatory.Controls.Add(comboBoxMode);
            flowLayoutPanelMandatory.Controls.Add(labelMinimumVersion);
            flowLayoutPanelMandatory.Controls.Add(textBoxMinimumVersion);
            flowLayoutPanelMandatory.Dock = System.Windows.Forms.DockStyle.Fill;
            flowLayoutPanelMandatory.Location = new System.Drawing.Point(126, 159);
            flowLayoutPanelMandatory.Margin = new System.Windows.Forms.Padding(0);
            flowLayoutPanelMandatory.Name = "flowLayoutPanelMandatory";
            flowLayoutPanelMandatory.Size = new System.Drawing.Size(583, 30);
            flowLayoutPanelMandatory.TabIndex = 13;
            flowLayoutPanelMandatory.WrapContents = false;
            // 
            // checkBoxMandatory
            // 
            checkBoxMandatory.Anchor = System.Windows.Forms.AnchorStyles.Left;
            checkBoxMandatory.AutoSize = true;
            checkBoxMandatory.Location = new System.Drawing.Point(3, 5);
            checkBoxMandatory.Name = "checkBoxMandatory";
            checkBoxMandatory.Size = new System.Drawing.Size(113, 19);
            checkBoxMandatory.TabIndex = 0;
            checkBoxMandatory.Text = "Re&quired update";
            checkBoxMandatory.UseVisualStyleBackColor = true;
            checkBoxMandatory.CheckedChanged += CheckBoxMandatoryCheckedChanged;
            // 
            // labelMode
            // 
            labelMode.Anchor = System.Windows.Forms.AnchorStyles.Left;
            labelMode.AutoSize = true;
            labelMode.Location = new System.Drawing.Point(122, 7);
            labelMode.Margin = new System.Windows.Forms.Padding(3);
            labelMode.Name = "labelMode";
            labelMode.Size = new System.Drawing.Size(41, 15);
            labelMode.TabIndex = 1;
            labelMode.Text = "&Mode:";
            // 
            // comboBoxMode
            // 
            comboBoxMode.Anchor = System.Windows.Forms.AnchorStyles.Left;
            comboBoxMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            comboBoxMode.FormattingEnabled = true;
            comboBoxMode.Items.AddRange(new object[] { "Normal", "Forced (no close button)", "Forced download (no dialog)" });
            comboBoxMode.Location = new System.Drawing.Point(169, 3);
            comboBoxMode.Name = "comboBoxMode";
            comboBoxMode.Size = new System.Drawing.Size(190, 23);
            comboBoxMode.TabIndex = 2;
            // 
            // labelMinimumVersion
            // 
            labelMinimumVersion.Anchor = System.Windows.Forms.AnchorStyles.Left;
            labelMinimumVersion.AutoSize = true;
            labelMinimumVersion.Location = new System.Drawing.Point(365, 7);
            labelMinimumVersion.Margin = new System.Windows.Forms.Padding(3);
            labelMinimumVersion.Name = "labelMinimumVersion";
            labelMinimumVersion.Size = new System.Drawing.Size(104, 15);
            labelMinimumVersion.TabIndex = 3;
            labelMinimumVersion.Text = "M&inimum version:";
            // 
            // textBoxMinimumVersion
            // 
            textBoxMinimumVersion.Anchor = System.Windows.Forms.AnchorStyles.Left;
            errorProvider.SetIconPadding(textBoxMinimumVersion, 2);
            textBoxMinimumVersion.Location = new System.Drawing.Point(475, 3);
            textBoxMinimumVersion.Margin = new System.Windows.Forms.Padding(3, 3, 21, 3);
            textBoxMinimumVersion.Name = "textBoxMinimumVersion";
            textBoxMinimumVersion.PlaceholderText = "1.2.0.0";
            textBoxMinimumVersion.Size = new System.Drawing.Size(110, 23);
            textBoxMinimumVersion.TabIndex = 4;
            textBoxMinimumVersion.TextChanged += FieldTextChanged;
            // 
            // labelExecutable
            // 
            labelExecutable.AutoSize = true;
            labelExecutable.Dock = System.Windows.Forms.DockStyle.Fill;
            labelExecutable.Location = new System.Drawing.Point(12, 194);
            labelExecutable.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            labelExecutable.Name = "labelExecutable";
            labelExecutable.Size = new System.Drawing.Size(111, 20);
            labelExecutable.TabIndex = 14;
            labelExecutable.Text = "&Executable:";
            // 
            // textBoxExecutable
            // 
            tableLayoutPanelUpdate.SetColumnSpan(textBoxExecutable, 2);
            textBoxExecutable.Dock = System.Windows.Forms.DockStyle.Fill;
            errorProvider.SetIconPadding(textBoxExecutable, 2);
            textBoxExecutable.Location = new System.Drawing.Point(129, 192);
            textBoxExecutable.Name = "textBoxExecutable";
            textBoxExecutable.PlaceholderText = "Used only for zip files: the app's path inside the installation folder if it changed";
            textBoxExecutable.Size = new System.Drawing.Size(577, 23);
            textBoxExecutable.TabIndex = 15;
            textBoxExecutable.TextChanged += FieldTextChanged;
            // 
            // labelInstallerArgs
            // 
            labelInstallerArgs.AutoSize = true;
            labelInstallerArgs.Dock = System.Windows.Forms.DockStyle.Fill;
            labelInstallerArgs.Location = new System.Drawing.Point(12, 224);
            labelInstallerArgs.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            labelInstallerArgs.Name = "labelInstallerArgs";
            labelInstallerArgs.Size = new System.Drawing.Size(111, 24);
            labelInstallerArgs.TabIndex = 16;
            labelInstallerArgs.Text = "Installer &arguments:";
            // 
            // textBoxInstallerArgs
            // 
            tableLayoutPanelUpdate.SetColumnSpan(textBoxInstallerArgs, 2);
            textBoxInstallerArgs.Dock = System.Windows.Forms.DockStyle.Fill;
            textBoxInstallerArgs.Location = new System.Drawing.Point(129, 222);
            textBoxInstallerArgs.Name = "textBoxInstallerArgs";
            textBoxInstallerArgs.PlaceholderText = "%path% is replaced with the app's folder";
            textBoxInstallerArgs.Size = new System.Drawing.Size(577, 23);
            textBoxInstallerArgs.TabIndex = 17;
            // 
            // toolStrip
            // 
            toolStrip.GripStyle = System.Windows.Forms.ToolStripGripStyle.Hidden;
            toolStrip.ImageScalingSize = new System.Drawing.Size(32, 32);
            toolStrip.Items.AddRange(new System.Windows.Forms.ToolStripItem[] { toolStripButtonOpen, toolStripButtonSave, toolStripButtonSign });
            toolStrip.LayoutStyle = System.Windows.Forms.ToolStripLayoutStyle.HorizontalStackWithOverflow;
            toolStrip.Location = new System.Drawing.Point(0, 0);
            toolStrip.Name = "toolStrip";
            toolStrip.Size = new System.Drawing.Size(734, 39);
            toolStrip.TabIndex = 1;
            // 
            // toolStripButtonOpen
            // 
            toolStripButtonOpen.Image = Properties.Resources.Open;
            toolStripButtonOpen.Name = "toolStripButtonOpen";
            toolStripButtonOpen.Size = new System.Drawing.Size(72, 36);
            toolStripButtonOpen.Text = "&Open";
            toolStripButtonOpen.ToolTipText = "Load XML file";
            toolStripButtonOpen.Click += ToolStripButtonOpenClick;
            // 
            // toolStripButtonSave
            // 
            toolStripButtonSave.Image = Properties.Resources.Save;
            toolStripButtonSave.Name = "toolStripButtonSave";
            toolStripButtonSave.Size = new System.Drawing.Size(67, 36);
            toolStripButtonSave.Text = "&Save";
            toolStripButtonSave.ToolTipText = "Save XML file";
            toolStripButtonSave.Click += ToolStripButtonSaveClick;
            // 
            // toolStripButtonSign
            // 
            toolStripButtonSign.Image = Properties.Resources.SignExisting;
            toolStripButtonSign.Name = "toolStripButtonSign";
            toolStripButtonSign.Size = new System.Drawing.Size(109, 36);
            toolStripButtonSign.Text = "Si&gn existing";
            toolStripButtonSign.ToolTipText = "Sign existing file";
            toolStripButtonSign.Click += ToolStripButtonSignClick;
            // 
            // errorProvider
            // 
            errorProvider.ContainerControl = this;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(734, 301);
            Controls.Add(tableLayoutPanelUpdate);
            Controls.Add(toolStrip);
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "MainForm";
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = "AppCast Signer";
            tableLayoutPanelUpdate.ResumeLayout(false);
            tableLayoutPanelUpdate.PerformLayout();
            flowLayoutPanelMandatory.ResumeLayout(false);
            flowLayoutPanelMandatory.PerformLayout();
            toolStrip.ResumeLayout(false);
            toolStrip.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)errorProvider).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tableLayoutPanelUpdate;
        private RequiredLabel labelVersion;
        private System.Windows.Forms.TextBox textBoxVersion;
        private RequiredLabel labelDownloadUrl;
        private System.Windows.Forms.TextBox textBoxDownloadUrl;
        private System.Windows.Forms.Label labelUpdateFile;
        private System.Windows.Forms.TextBox textBoxUpdateFile;
        private System.Windows.Forms.Button buttonBrowseUpdateFile;
        private System.Windows.Forms.Label labelChecksum;
        private System.Windows.Forms.TextBox textBoxChecksum;
        private System.Windows.Forms.ComboBox comboBoxHashAlgorithm;
        private System.Windows.Forms.Label labelChangelogUrl;
        private System.Windows.Forms.TextBox textBoxChangelogUrl;
        private System.Windows.Forms.Label labelMandatory;
        private System.Windows.Forms.FlowLayoutPanel flowLayoutPanelMandatory;
        private System.Windows.Forms.CheckBox checkBoxMandatory;
        private System.Windows.Forms.Label labelMode;
        private System.Windows.Forms.ComboBox comboBoxMode;
        private System.Windows.Forms.Label labelMinimumVersion;
        private System.Windows.Forms.TextBox textBoxMinimumVersion;
        private System.Windows.Forms.Label labelExecutable;
        private System.Windows.Forms.TextBox textBoxExecutable;
        private System.Windows.Forms.Label labelInstallerArgs;
        private System.Windows.Forms.TextBox textBoxInstallerArgs;
        private System.Windows.Forms.ToolStrip toolStrip;
        private System.Windows.Forms.ToolStripButton toolStripButtonOpen;
        private System.Windows.Forms.ToolStripButton toolStripButtonSave;
        private System.Windows.Forms.ToolStripButton toolStripButtonSign;
        private System.Windows.Forms.ErrorProvider errorProvider;
    }
}
