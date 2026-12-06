using System.Windows;

namespace YoutubeMp3Downloader.Services;

public sealed class ClipboardService
{
    public string? GetText()
    {
        try
        {
            return Clipboard.ContainsText() ? Clipboard.GetText().Trim() : null;
        }
        catch (Exception)
        {
            // The clipboard may be temporarily locked by another application.
            return null;
        }
    }

    public void SetText(string text) => Clipboard.SetText(text);
}
