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
            // Буфер обмена может быть временно занят другим приложением.
            return null;
        }
    }

    public void SetText(string text) => Clipboard.SetText(text);
}
