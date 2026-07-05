using System.Windows;
using System.Windows.Threading;

namespace PasswordManager.Helpers;

public static class ClipboardHelper
{
    public static void CopyText(string text, int clearAfterSeconds = 30)
    {
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        Clipboard.SetText(text);

        if (clearAfterSeconds <= 0)
        {
            return;
        }

        var timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(clearAfterSeconds)
        };

        timer.Tick += (_, _) =>
        {
            timer.Stop();
            try
            {
                if (Clipboard.ContainsText() && Clipboard.GetText() == text)
                {
                    Clipboard.Clear();
                }
            }
            catch
            {
                // Clipboard access can fail if another app holds it.
            }
        };

        timer.Start();
    }
}
