using System;
using System.Text;
using System.Windows.Forms;

namespace AppCastSigner;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Older AppCast files may declare a code page such as windows-1252, which .NET doesn't include by default.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}