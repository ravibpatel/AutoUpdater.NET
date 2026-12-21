namespace AppCastSigner
{
    partial class SignDialog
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
            tableLayoutPanel = new System.Windows.Forms.TableLayoutPanel();
            labelQuestion = new System.Windows.Forms.Label();
            labelPrivateKey = new System.Windows.Forms.Label();
            textBoxPrivateKey = new System.Windows.Forms.TextBox();
            flowLayoutPanelKeyButtons = new System.Windows.Forms.FlowLayoutPanel();
            buttonBrowseKey = new System.Windows.Forms.Button();
            buttonNewKey = new System.Windows.Forms.Button();
            labelPassword = new System.Windows.Forms.Label();
            textBoxPassword = new System.Windows.Forms.TextBox();
            flowLayoutPanelButtons = new System.Windows.Forms.FlowLayoutPanel();
            buttonSkip = new System.Windows.Forms.Button();
            buttonSign = new System.Windows.Forms.Button();
            errorProvider = new System.Windows.Forms.ErrorProvider(components);
            tableLayoutPanel.SuspendLayout();
            flowLayoutPanelKeyButtons.SuspendLayout();
            flowLayoutPanelButtons.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)errorProvider).BeginInit();
            SuspendLayout();
            // 
            // tableLayoutPanel
            // 
            tableLayoutPanel.ColumnCount = 3;
            tableLayoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            tableLayoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            tableLayoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            tableLayoutPanel.Controls.Add(labelQuestion, 0, 0);
            tableLayoutPanel.Controls.Add(labelPrivateKey, 0, 1);
            tableLayoutPanel.Controls.Add(textBoxPrivateKey, 1, 1);
            tableLayoutPanel.Controls.Add(flowLayoutPanelKeyButtons, 2, 1);
            tableLayoutPanel.Controls.Add(labelPassword, 0, 2);
            tableLayoutPanel.Controls.Add(textBoxPassword, 1, 2);
            tableLayoutPanel.Controls.Add(flowLayoutPanelButtons, 0, 3);
            tableLayoutPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            tableLayoutPanel.Location = new System.Drawing.Point(0, 0);
            tableLayoutPanel.Name = "tableLayoutPanel";
            tableLayoutPanel.Padding = new System.Windows.Forms.Padding(9);
            tableLayoutPanel.RowCount = 4;
            tableLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle());
            tableLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 100F));
            tableLayoutPanel.Size = new System.Drawing.Size(534, 140);
            tableLayoutPanel.TabIndex = 0;
            // 
            // labelQuestion
            // 
            labelQuestion.AutoSize = true;
            tableLayoutPanel.SetColumnSpan(labelQuestion, 3);
            labelQuestion.Location = new System.Drawing.Point(12, 12);
            labelQuestion.Margin = new System.Windows.Forms.Padding(3, 3, 3, 9);
            labelQuestion.Name = "labelQuestion";
            labelQuestion.Size = new System.Drawing.Size(205, 15);
            labelQuestion.TabIndex = 0;
            labelQuestion.Text = "Do you want to sign the AppCast file?";
            // 
            // labelPrivateKey
            // 
            labelPrivateKey.AutoSize = true;
            labelPrivateKey.Dock = System.Windows.Forms.DockStyle.Fill;
            labelPrivateKey.Location = new System.Drawing.Point(12, 41);
            labelPrivateKey.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            labelPrivateKey.Name = "labelPrivateKey";
            labelPrivateKey.Size = new System.Drawing.Size(67, 19);
            labelPrivateKey.TabIndex = 1;
            labelPrivateKey.Text = "Private &key:";
            // 
            // textBoxPrivateKey
            // 
            textBoxPrivateKey.Dock = System.Windows.Forms.DockStyle.Fill;
            errorProvider.SetIconPadding(textBoxPrivateKey, 2);
            textBoxPrivateKey.Location = new System.Drawing.Point(85, 39);
            textBoxPrivateKey.Margin = new System.Windows.Forms.Padding(3, 3, 21, 3);
            textBoxPrivateKey.Name = "textBoxPrivateKey";
            textBoxPrivateKey.Size = new System.Drawing.Size(231, 23);
            textBoxPrivateKey.TabIndex = 2;
            textBoxPrivateKey.TextChanged += TextBoxPrivateKeyTextChanged;
            // 
            // flowLayoutPanelKeyButtons
            // 
            flowLayoutPanelKeyButtons.AutoSize = true;
            flowLayoutPanelKeyButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            flowLayoutPanelKeyButtons.Controls.Add(buttonBrowseKey);
            flowLayoutPanelKeyButtons.Controls.Add(buttonNewKey);
            flowLayoutPanelKeyButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            flowLayoutPanelKeyButtons.Location = new System.Drawing.Point(337, 36);
            flowLayoutPanelKeyButtons.Margin = new System.Windows.Forms.Padding(0);
            flowLayoutPanelKeyButtons.Name = "flowLayoutPanelKeyButtons";
            flowLayoutPanelKeyButtons.Size = new System.Drawing.Size(188, 29);
            flowLayoutPanelKeyButtons.TabIndex = 3;
            flowLayoutPanelKeyButtons.WrapContents = false;
            // 
            // buttonBrowseKey
            // 
            buttonBrowseKey.AutoSize = true;
            buttonBrowseKey.Image = Properties.Resources.Browse;
            buttonBrowseKey.Location = new System.Drawing.Point(3, 3);
            buttonBrowseKey.MaximumSize = new System.Drawing.Size(90, 23);
            buttonBrowseKey.MinimumSize = new System.Drawing.Size(75, 0);
            buttonBrowseKey.Name = "buttonBrowseKey";
            buttonBrowseKey.Padding = new System.Windows.Forms.Padding(3, 0, 3, 0);
            buttonBrowseKey.Size = new System.Drawing.Size(86, 23);
            buttonBrowseKey.TabIndex = 0;
            buttonBrowseKey.Text = "&Browse...";
            buttonBrowseKey.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
            buttonBrowseKey.UseVisualStyleBackColor = true;
            buttonBrowseKey.Click += ButtonBrowseKeyClick;
            // 
            // buttonNewKey
            // 
            buttonNewKey.AutoSize = true;
            buttonNewKey.Image = Properties.Resources.New;
            buttonNewKey.Location = new System.Drawing.Point(95, 3);
            buttonNewKey.MaximumSize = new System.Drawing.Size(90, 23);
            buttonNewKey.MinimumSize = new System.Drawing.Size(75, 0);
            buttonNewKey.Name = "buttonNewKey";
            buttonNewKey.Padding = new System.Windows.Forms.Padding(3, 0, 3, 0);
            buttonNewKey.Size = new System.Drawing.Size(90, 23);
            buttonNewKey.TabIndex = 1;
            buttonNewKey.Text = "&New...";
            buttonNewKey.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
            buttonNewKey.UseVisualStyleBackColor = true;
            buttonNewKey.Click += ButtonNewKeyClick;
            // 
            // labelPassword
            // 
            labelPassword.AutoSize = true;
            labelPassword.Dock = System.Windows.Forms.DockStyle.Fill;
            labelPassword.Location = new System.Drawing.Point(12, 70);
            labelPassword.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            labelPassword.Name = "labelPassword";
            labelPassword.Size = new System.Drawing.Size(67, 19);
            labelPassword.TabIndex = 4;
            labelPassword.Text = "&Password:";
            // 
            // textBoxPassword
            // 
            textBoxPassword.Dock = System.Windows.Forms.DockStyle.Fill;
            errorProvider.SetIconPadding(textBoxPassword, 2);
            textBoxPassword.Location = new System.Drawing.Point(85, 68);
            textBoxPassword.Margin = new System.Windows.Forms.Padding(3, 3, 21, 3);
            textBoxPassword.Name = "textBoxPassword";
            textBoxPassword.Size = new System.Drawing.Size(231, 23);
            textBoxPassword.TabIndex = 5;
            textBoxPassword.UseSystemPasswordChar = true;
            textBoxPassword.TextChanged += FieldTextChanged;
            // 
            // flowLayoutPanelButtons
            // 
            flowLayoutPanelButtons.AutoSize = true;
            flowLayoutPanelButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            tableLayoutPanel.SetColumnSpan(flowLayoutPanelButtons, 3);
            flowLayoutPanelButtons.Controls.Add(buttonSkip);
            flowLayoutPanelButtons.Controls.Add(buttonSign);
            flowLayoutPanelButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            flowLayoutPanelButtons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            flowLayoutPanelButtons.Location = new System.Drawing.Point(9, 100);
            flowLayoutPanelButtons.Margin = new System.Windows.Forms.Padding(0, 6, 0, 0);
            flowLayoutPanelButtons.Name = "flowLayoutPanelButtons";
            flowLayoutPanelButtons.Size = new System.Drawing.Size(516, 31);
            flowLayoutPanelButtons.TabIndex = 6;
            flowLayoutPanelButtons.WrapContents = false;
            // 
            // buttonSkip
            // 
            buttonSkip.AutoSize = true;
            buttonSkip.DialogResult = System.Windows.Forms.DialogResult.No;
            buttonSkip.Location = new System.Drawing.Point(438, 3);
            buttonSkip.MaximumSize = new System.Drawing.Size(0, 23);
            buttonSkip.MinimumSize = new System.Drawing.Size(75, 0);
            buttonSkip.Name = "buttonSkip";
            buttonSkip.Size = new System.Drawing.Size(75, 23);
            buttonSkip.TabIndex = 1;
            buttonSkip.Text = "Sk&ip";
            buttonSkip.UseVisualStyleBackColor = true;
            // 
            // buttonSign
            // 
            buttonSign.AutoSize = true;
            buttonSign.Location = new System.Drawing.Point(357, 3);
            buttonSign.MaximumSize = new System.Drawing.Size(0, 23);
            buttonSign.MinimumSize = new System.Drawing.Size(75, 0);
            buttonSign.Name = "buttonSign";
            buttonSign.Size = new System.Drawing.Size(75, 23);
            buttonSign.TabIndex = 0;
            buttonSign.Text = "&Sign";
            buttonSign.UseVisualStyleBackColor = true;
            buttonSign.Click += ButtonSignClick;
            // 
            // errorProvider
            // 
            errorProvider.ContainerControl = this;
            // 
            // SignDialog
            // 
            AcceptButton = buttonSign;
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            ClientSize = new System.Drawing.Size(534, 140);
            Controls.Add(tableLayoutPanel);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "SignDialog";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "Sign AppCast File";
            tableLayoutPanel.ResumeLayout(false);
            tableLayoutPanel.PerformLayout();
            flowLayoutPanelKeyButtons.ResumeLayout(false);
            flowLayoutPanelKeyButtons.PerformLayout();
            flowLayoutPanelButtons.ResumeLayout(false);
            flowLayoutPanelButtons.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)errorProvider).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel;
        private System.Windows.Forms.Label labelQuestion;
        private System.Windows.Forms.Label labelPrivateKey;
        private System.Windows.Forms.TextBox textBoxPrivateKey;
        private System.Windows.Forms.FlowLayoutPanel flowLayoutPanelKeyButtons;
        private System.Windows.Forms.Button buttonBrowseKey;
        private System.Windows.Forms.Button buttonNewKey;
        private System.Windows.Forms.Label labelPassword;
        private System.Windows.Forms.TextBox textBoxPassword;
        private System.Windows.Forms.FlowLayoutPanel flowLayoutPanelButtons;
        private System.Windows.Forms.Button buttonSkip;
        private System.Windows.Forms.Button buttonSign;
        private System.Windows.Forms.ErrorProvider errorProvider;
    }
}
