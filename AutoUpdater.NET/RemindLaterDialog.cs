using System;
using System.Windows.Forms;

namespace AutoUpdaterDotNET;

internal partial class RemindLaterDialog : Form
{
    public RemindLaterDialog(bool topMost)
    {
        InitializeComponent();
        TopMost = topMost;
    }

    public TimeSpan ReminderAfter { get; private set; }

    private void RemindLaterDialogLoad(object sender, EventArgs e)
    {
        comboBoxRemindLater.SelectedIndex = 0;
        radioButtonYes.Checked = true;
    }

    private void ButtonOkClick(object sender, EventArgs e)
    {
        if (radioButtonYes.Checked)
        {
            switch (comboBoxRemindLater.SelectedIndex)
            {
                case 0:
                    ReminderAfter = TimeSpan.FromMinutes(30);
                    break;
                case 1:
                    ReminderAfter = TimeSpan.FromHours(12);
                    break;
                case 2:
                    ReminderAfter = TimeSpan.FromDays(1);
                    break;
                case 3:
                    ReminderAfter = TimeSpan.FromDays(2);
                    break;
                case 4:
                    ReminderAfter = TimeSpan.FromDays(4);
                    break;
                case 5:
                    ReminderAfter = TimeSpan.FromDays(8);
                    break;
                case 6:
                    ReminderAfter = TimeSpan.FromDays(10);
                    break;
            }

            DialogResult = DialogResult.OK;
        }
        else
        {
            DialogResult = DialogResult.Abort;
        }
    }

    private void RadioButtonYesCheckedChanged(object sender, EventArgs e)
    {
        comboBoxRemindLater.Enabled = radioButtonYes.Checked;
    }
}