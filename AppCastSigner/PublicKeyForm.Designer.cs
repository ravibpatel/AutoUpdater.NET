namespace AppCastSigner
{
    partial class PublicKeyForm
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
            labelPublicKey = new System.Windows.Forms.Label();
            textBoxPublicKey = new System.Windows.Forms.TextBox();
            buttonCopy = new System.Windows.Forms.Button();
            buttonOK = new System.Windows.Forms.Button();
            timerCopied = new System.Windows.Forms.Timer(components);
            tableLayoutPanel.SuspendLayout();
            SuspendLayout();
            // 
            // tableLayoutPanel
            // 
            tableLayoutPanel.ColumnCount = 2;
            tableLayoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            tableLayoutPanel.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            tableLayoutPanel.Controls.Add(labelPublicKey, 0, 0);
            tableLayoutPanel.Controls.Add(textBoxPublicKey, 0, 1);
            tableLayoutPanel.Controls.Add(buttonCopy, 1, 1);
            tableLayoutPanel.Controls.Add(buttonOK, 1, 2);
            tableLayoutPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            tableLayoutPanel.Location = new System.Drawing.Point(0, 0);
            tableLayoutPanel.Name = "tableLayoutPanel";
            tableLayoutPanel.Padding = new System.Windows.Forms.Padding(9);
            tableLayoutPanel.RowCount = 3;
            tableLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 60F));
            tableLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 20F));
            tableLayoutPanel.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 20F));
            tableLayoutPanel.Size = new System.Drawing.Size(534, 171);
            tableLayoutPanel.TabIndex = 0;
            // 
            // labelPublicKey
            // 
            labelPublicKey.AutoSize = true;
            tableLayoutPanel.SetColumnSpan(labelPublicKey, 2);
            labelPublicKey.Dock = System.Windows.Forms.DockStyle.Fill;
            labelPublicKey.Location = new System.Drawing.Point(12, 12);
            labelPublicKey.Margin = new System.Windows.Forms.Padding(3);
            labelPublicKey.MaximumSize = new System.Drawing.Size(432, 0);
            labelPublicKey.Name = "labelPublicKey";
            labelPublicKey.Size = new System.Drawing.Size(432, 85);
            labelPublicKey.TabIndex = 0;
            labelPublicKey.Text = "The file is signed and saved. Upload it unchanged, as any edit breaks the signature.\r\n\r\nSet this &public key as AutoUpdater.PublicKey in your app:";
            // 
            // textBoxPublicKey
            // 
            textBoxPublicKey.Anchor = System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            textBoxPublicKey.Location = new System.Drawing.Point(12, 103);
            textBoxPublicKey.Name = "textBoxPublicKey";
            textBoxPublicKey.ReadOnly = true;
            textBoxPublicKey.Size = new System.Drawing.Size(429, 23);
            textBoxPublicKey.TabIndex = 1;
            // 
            // buttonCopy
            // 
            buttonCopy.AutoSize = true;
            buttonCopy.Dock = System.Windows.Forms.DockStyle.Fill;
            buttonCopy.Image = Properties.Resources.Copy;
            buttonCopy.Location = new System.Drawing.Point(447, 103);
            buttonCopy.MaximumSize = new System.Drawing.Size(0, 23);
            buttonCopy.Name = "buttonCopy";
            buttonCopy.Padding = new System.Windows.Forms.Padding(3, 0, 3, 0);
            buttonCopy.Size = new System.Drawing.Size(75, 23);
            buttonCopy.TabIndex = 2;
            buttonCopy.Text = "&Copy";
            buttonCopy.TextImageRelation = System.Windows.Forms.TextImageRelation.ImageBeforeText;
            buttonCopy.UseVisualStyleBackColor = true;
            buttonCopy.Click += ButtonCopyClick;
            // 
            // buttonOK
            // 
            buttonOK.AutoSize = true;
            buttonOK.DialogResult = System.Windows.Forms.DialogResult.OK;
            buttonOK.Location = new System.Drawing.Point(447, 133);
            buttonOK.MaximumSize = new System.Drawing.Size(75, 23);
            buttonOK.Name = "buttonOK";
            buttonOK.Size = new System.Drawing.Size(75, 23);
            buttonOK.TabIndex = 3;
            buttonOK.Text = "OK";
            buttonOK.UseVisualStyleBackColor = true;
            // 
            // timerCopied
            // 
            timerCopied.Interval = 500;
            timerCopied.Tick += TimerCopiedTick;
            // 
            // PublicKeyForm
            // 
            AcceptButton = buttonOK;
            AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
            CancelButton = buttonOK;
            ClientSize = new System.Drawing.Size(534, 171);
            Controls.Add(tableLayoutPanel);
            FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Name = "PublicKeyForm";
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            Text = "Public Key";
            tableLayoutPanel.ResumeLayout(false);
            tableLayoutPanel.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private System.Windows.Forms.TableLayoutPanel tableLayoutPanel;
        private System.Windows.Forms.Label labelPublicKey;
        private System.Windows.Forms.TextBox textBoxPublicKey;
        private System.Windows.Forms.Button buttonCopy;
        private System.Windows.Forms.Timer timerCopied;
        private System.Windows.Forms.Button buttonOK;
    }
}
