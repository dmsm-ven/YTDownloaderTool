using System.IO;

namespace YoutubeMp3Downloader.Services;

public static class AppPaths
{
    public const string ToolsDirectory = @"C:\Tools\yt-dlp";
    public static string YtDlpPath => Path.Combine(ToolsDirectory, "yt-dlp.exe");
    public static string FfmpegPath => Path.Combine(ToolsDirectory, "ffmpeg.exe");
    public static string CookiesPath => Path.Combine(ToolsDirectory, "youtube-cookies.txt");
    public static string DownloadsDirectory =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
}
