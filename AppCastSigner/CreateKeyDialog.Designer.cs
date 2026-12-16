namespace AppCastSigner
{
    partial class CreateKeyDialog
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
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(CreateKeyDialog));
            tableLayoutPanel = new System.Windows.Forms.TableLayoutPanel();
            labelPassword = new System.Windows.Forms.Label();
            textBoxPassword = new System.Windows.Forms.TextBox();
            labelConfirmPassword = new System.Windows.Forms.Label();
            textBoxConfirmPassword = new System.Windows.Forms.TextBox();
            labelNote = new System.Windows.Forms.Label();
            flowLayoutPanelButtons = new System.Windows.Forms.FlowLayoutPanel();
            buttonCancel = new System.Windows.Forms.Button();
            buttonCreate = new System.Windows.Forms.Button();
            errorProvider = new System.Windows.Forms.ErrorProvider(components);
            tableLayoutPanel.SuspendLayout();
            flowLayoutPanelButtons.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)errorProvider).BeginInit();
            SuspendLayout();
            // 
            // tableLayoutPanel
            // 
            tableLayoutPanel.AutoSize = true;
            tableLayoutPanel.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            tableLayoutPanel.ColumnCount = 2;
            tableLayoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            tableLayoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            tableLayoutPanel.Controls.Add(labelPassword, 0, 0);
            tableLayoutPanel.Controls.Add(textBoxPassword, 1, 0);
            tableLayoutPanel.Controls.Add(labelConfirmPassword, 0, 1);
            tableLayoutPanel.Controls.Add(textBoxConfirmPassword, 1, 1);
            tableLayoutPanel.Controls.Add(labelNote, 0, 2);
            tableLayoutPanel.Controls.Add(flowLayoutPanelButtons, 0, 3);
            tableLayoutPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            tableLayoutPanel.Location = new System.Drawing.Point(0, 0);
            tableLayoutPanel.Name = "tableLayoutPanel";
            tableLayoutPanel.Padding = new System.Windows.Forms.Padding(9);
            tableLayoutPanel.RowCount = 4;
            tableLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 20F));
            tableLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 20F));
            tableLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 40F));
            tableLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 20F));
            tableLayoutPanel.Size = new System.Drawing.Size(534, 171);
            tableLayoutPanel.TabIndex = 0;
            // 
            // labelPassword
            // 
            labelPassword.AutoSize = true;
            labelPassword.Dock = System.Windows.Forms.DockStyle.Fill;
            labelPassword.Location = new System.Drawing.Point(12, 14);
            labelPassword.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            labelPassword.Name = "labelPassword";
            labelPassword.Size = new System.Drawing.Size(107, 20);
            labelPassword.TabIndex = 0;
            labelPassword.Text = "&Password:";
            // 
            // textBoxPassword
            // 
            textBoxPassword.Dock = System.Windows.Forms.DockStyle.Fill;
            errorProvider.SetIconPadding(textBoxPassword, 2);
            textBoxPassword.Location = new System.Drawing.Point(125, 12);
            textBoxPassword.Margin = new System.Windows.Forms.Padding(3, 3, 21, 3);
            textBoxPassword.Name = "textBoxPassword";
            textBoxPassword.Size = new System.Drawing.Size(379, 23);
            textBoxPassword.TabIndex = 1;
            textBoxPassword.UseSystemPasswordChar = true;
            textBoxPassword.TextChanged += FieldTextChanged;
            // 
            // labelConfirmPassword
            // 
            labelConfirmPassword.AutoSize = true;
            labelConfirmPassword.Dock = System.Windows.Forms.DockStyle.Fill;
            labelConfirmPassword.Location = new System.Drawing.Point(12, 44);
            labelConfirmPassword.Margin = new System.Windows.Forms.Padding(3, 5, 3, 5);
            labelConfirmPassword.Name = "labelConfirmPassword";
            labelConfirmPassword.Size = new System.Drawing.Size(107, 20);
            labelConfirmPassword.TabIndex = 2;
            labelConfirmPassword.Text = "C&onfirm password:";
            // 
            // textBoxConfirmPassword
            // 
            textBoxConfirmPassword.Dock = System.Windows.Forms.DockStyle.Fill;
            errorProvider.SetIconPadding(textBoxConfirmPassword, 2);
            textBoxConfirmPassword.Location = new System.Drawing.Point(125, 42);
            textBoxConfirmPassword.Margin = new System.Windows.Forms.Padding(3, 3, 21, 3);
            textBoxConfirmPassword.Name = "textBoxConfirmPassword";
            textBoxConfirmPassword.Size = new System.Drawing.Size(379, 23);
            textBoxConfirmPassword.TabIndex = 3;
            textBoxConfirmPassword.UseSystemPasswordChar = true;
            textBoxConfirmPassword.TextChanged += FieldTextChanged;
            // 
            // labelNote
            // 
            labelNote.AutoSize = true;
            tableLayoutPanel.SetColumnSpan(labelNote, 2);
            labelNote.Dock = System.Windows.Forms.DockStyle.Fill;
            labelNote.Location = new System.Drawing.Point(12, 72);
            labelNote.Margin = new System.Windows.Forms.Padding(3);
            labelNote.Name = "labelNote";
            labelNote.Size = new System.Drawing.Size(510, 55);
            labelNote.TabIndex = 4;
            labelNote.Text = resources.GetString("labelNote.Text");
            // 
            // flowLayoutPanelButtons
            // 
            flowLayoutPanelButtons.Anchor = System.Windows.Forms.AnchorStyles.Right;
            flowLayoutPanelButtons.AutoSize = true;
            flowLayoutPanelButtons.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            tableLayoutPanel.SetColumnSpan(flowLayoutPanelButtons, 2);
            flowLayoutPanelButtons.Controls.Add(buttonCancel);
            flowLayoutPanelButtons.Controls.Add(buttonCreate);
            flowLayoutPanelButtons.FlowDirection = System.Windows.Forms.FlowDirection.RightToLeft;
            flowLayoutPanelButtons.Location = new System.Drawing.Point(363, 131);
            flowLayoutPanelButtons.Margin = new System.Windows.Forms.Padding(0);
            flowLayoutPanelButtons.Name = "flowLayoutPanelButtons";
            flowLayoutPanelButtons.Size = new System.Drawing.Size(162, 29);
            flowLayoutPanelButtons.TabIndex = 5;
            flowLayoutPanelButtons.WrapContents = false;
            // 
            // buttonCancel
            // 
            buttonCancel.AutoSize = true;
            buttonCancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            buttonCancel.Location = new System.Drawing.Point(84, 3);
            buttonCancel.MaximumSize = new System.Drawing.Size(0, 23);
            buttonCancel.MinimumSize = new System.Drawing.Size(75, 0);
            buttonCancel.Name = "buttonCancel";
            buttonCancel.Size = new System.Drawing.Size(75, 23);
            buttonCancel.TabIndex = 1;
            buttonCancel.Text = "Cancel";
            buttonCancel.UseVisualStyleBackColor = true;
            // 
            // buttonCreate
            // 
            buttonCreate.AutoSize = true;
            buttonCreate.Location = new System.Drawing.Point(3, 3);
            buttonCreate.MaximumSize = new System.Drawing.Size(0, 23);
            buttonCreate.MinimumSize = new System.Drawing.Size(75, 0);
            buttonCreate.Name = "buttonCreate";
            buttonCreate.Size = new System.Drawing.Size(75, 23);
            buttonCreate.TabIndex = 0;
            buttonCreate.Text = "&Create...";
            buttonCreate.UseVisualStyleBackColor = true;
            buttonCreate.Click += ButtonCreateClick;
            // 
            // errorProvider
            // 
            errorProvider.ContainerControl = this;
            // 
            // CreateKeyDialog
            // 
            AcceptButton = buttonCreate;
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            CancelButton = buttonCancel;
            ClientSize = new System.Drawing.Size(534, 171);
            Controls.Add(tableLayoutPanel);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "CreateKeyDialog";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "New Signing Key";
            tableLayoutPanel.ResumeLayout(false);
            tableLayoutPanel.PerformLayout();
            flowLayoutPanelButtons.ResumeLayout(false);
            flowLayoutPanelButtons.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)errorProvider).EndInit();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel;
        private System.Windows.Forms.Label labelPassword;
        private System.Windows.Forms.TextBox textBoxPassword;
        private System.Windows.Forms.Label labelConfirmPassword;
        private System.Windows.Forms.TextBox textBoxConfirmPassword;
        private System.Windows.Forms.Label labelNote;
        private System.Windows.Forms.FlowLayoutPanel flowLayoutPanelButtons;
        private System.Windows.Forms.Button buttonCancel;
        private System.Windows.Forms.Button buttonCreate;
        private System.Windows.Forms.ErrorProvider errorProvider;
    }
}
