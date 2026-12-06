using System.Drawing;
using System.Windows.Forms;

namespace AppCastSigner;

/// <summary>
///     A label for a required field, which draws a red asterisk after its text.
/// </summary>
public class RequiredLabel : Label
{
    private const string Asterisk = "*";

    public override Size GetPreferredSize(Size proposedSize)
    {
        Size size = base.GetPreferredSize(proposedSize);
        size.Width += MeasureText(Asterisk).Width;
        return size;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);

        // The label draws its text at the top left, so the asterisk starts where the text ends.
        var location = new Point(Padding.Left + MeasureText(Text).Width, Padding.Top);
        TextRenderer.DrawText(e.Graphics, Asterisk, Font, location, Enabled ? Color.Red : SystemColors.GrayText,
            GetTextFormatFlags());
    }

    private Size MeasureText(string text)
    {
        return TextRenderer.MeasureText(text, Font, Size.Empty, GetTextFormatFlags());
    }

    // Matches how the label measures its own text, where "&" only marks the access key.
    private TextFormatFlags GetTextFormatFlags()
    {
        return UseMnemonic ? TextFormatFlags.Default : TextFormatFlags.NoPrefix;
    }
}
