using System.Diagnostics;
using System.Globalization;
using System.IO;

namespace YoutubeMp3Downloader.Services;

public static class ToolVersionChecker
{
    private const string YtDlpReleaseUrl = "https://github.com/yt-dlp/yt-dlp/releases/latest";
    private const string FfmpegReleaseUrl = "https://github.com/BtbN/FFmpeg-Builds/releases/latest";

    public static async Task<string?> GetWarningsAsync(CancellationToken cancellationToken = default)
    {
        var warnings = new List<string>();

        if (File.Exists(AppPaths.YtDlpPath))
        {
            var version = await GetYtDlpVersionDateAsync(cancellationToken);
            if (version is not null && version.Value < DateTime.UtcNow.AddMonths(-3))
            {
                warnings.Add(
                    $"yt-dlp is outdated (version date: {version.Value:yyyy-MM-dd}). " +
                    $"The recommended update interval is 3 months.\n" +
                    $"Download: {YtDlpReleaseUrl}\n" +
                    $"Replace the file here: {AppPaths.YtDlpPath}");
            }
        }

        if (File.Exists(AppPaths.FfmpegPath))
        {
            var fileDate = File.GetLastWriteTimeUtc(AppPaths.FfmpegPath);
            if (fileDate < DateTime.UtcNow.AddMonths(-6))
            {
                warnings.Add(
                    $"FFmpeg may be outdated (file date: {fileDate:yyyy-MM-dd}). " +
                    $"The recommended update interval is 6 months. " +
                    $"The date is based on the executable's last-modified timestamp.\n" +
                    $"Download: {FfmpegReleaseUrl}\n" +
                    $"Replace ffmpeg.exe (and ffprobe.exe, if included) here: {AppPaths.ToolsDirectory}");
            }
        }

        return warnings.Count == 0
            ? null
            : "An update is recommended for the following tool(s):\n\n" +
              string.Join("\n\n", warnings);
    }

    private static async Task<DateTime?> GetYtDlpVersionDateAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = AppPaths.YtDlpPath,
                WorkingDirectory = AppPaths.ToolsDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true
            };
            startInfo.ArgumentList.Add("--version");

            using var process = Process.Start(startInfo);
            if (process is null)
                return null;

            var outputTask = process.StandardOutput.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
            var output = (await outputTask).Trim();

            if (process.ExitCode != 0)
                return null;

            return DateTime.TryParseExact(
                output,
                "yyyy.MM.dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var date)
                ? date
                : null;
        }
        catch
        {
            // A version check must never prevent the application from starting.
            return null;
        }
    }
}
