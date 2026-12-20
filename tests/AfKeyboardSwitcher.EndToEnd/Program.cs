using System.Diagnostics;
using System.Text;

namespace AfKeyboardSwitcher.EndToEnd;

internal static class Program
{
    /// <summary>The argument is the path of AfKeyboardSwitcher.exe. The application must not be running yet.</summary>
    [STAThread]
    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (args.Length != 1 || Process.GetProcessesByName("AfKeyboardSwitcher").Length > 0)
        {
            Console.Error.WriteLine("Usage: AfKeyboardSwitcher.EndToEnd <AfKeyboardSwitcher.exe>. Exit the running one first.");
            return 2;
        }

        // Only the common contents of the user's clipboard are brought back.
        var text = Clipboard.ContainsText() ? Clipboard.GetText() : null;
        var image = Clipboard.ContainsImage() ? Clipboard.GetImage() : null;
        using var application = Process.Start(args[0]);

        try
        {
            Thread.Sleep(2000);
            using var form = new TestForm();
            Application.Run(form);

            if (application.HasExited)
            {
                Console.WriteLine($"FAIL  the application exited with code {application.ExitCode}");
                return 1;
            }

            Console.WriteLine(form.FailureCount == 0 ? "All passed" : $"Failed: {form.FailureCount}");
            return form.FailureCount == 0 ? 0 : 1;
        }
        finally
        {
            if (!application.HasExited)
            {
                application.Kill();
            }

            if (text is not null)
            {
                Clipboard.SetText(text);
            }
            else if (image is not null)
            {
                Clipboard.SetImage(image);
            }
        }
    }
}
