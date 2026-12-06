using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace YoutubeMp3Downloader.Services;

public static class VersionInfoService
{
    private const string YtDlpApiUrl = "https://api.github.com/repos/yt-dlp/yt-dlp/releases/latest";
    private const string FfmpegApiUrl = "https://api.github.com/repos/BtbN/FFmpeg-Builds/releases/latest";

    private static readonly HttpClient HttpClient = CreateHttpClient();

    public static async Task<string> GetInfoAsync(CancellationToken cancellationToken = default)
    {
        var lines = new List<string>();
        var assembly = Assembly.GetEntryAssembly() ?? Assembly.GetExecutingAssembly();
        var version = assembly.GetName().Version?.ToString(3) ?? "Unknown";
        var buildDateText = assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(x => x.Key == "BuildDateUtc")?.Value;

        lines.Add("1. APPLICATION");
        lines.Add($"Version: {version}");

        if (DateTime.TryParse(buildDateText, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var appBuildDate))
            lines.Add($"Build date: {FormatDate(appBuildDate)} ({GetAgeText(appBuildDate)})");
        else
            lines.Add("Build date: Unknown");

        lines.Add(string.Empty);
        lines.Add("2. yt-dlp");
        var ytLocal = await GetYtDlpLocalInfoAsync(cancellationToken);
        lines.Add($"Installed version: {ytLocal.Version}");
        lines.Add($"Build date: {FormatDate(ytLocal.BuildDate)} ({GetAgeText(ytLocal.BuildDate)})");
        lines.Add(await GetLatestReleaseInfoAsync(YtDlpApiUrl, ytLocal.BuildDate, cancellationToken));

        lines.Add(string.Empty);
        lines.Add("3. FFmpeg");
        var ffmpegLocal = await GetFfmpegLocalInfoAsync(cancellationToken);
        lines.Add($"Installed version: {ffmpegLocal.Version}");
        lines.Add($"Build date (file timestamp): {FormatDate(ffmpegLocal.BuildDate)} ({GetAgeText(ffmpegLocal.BuildDate)})");
        lines.Add(await GetLatestReleaseInfoAsync(FfmpegApiUrl, ffmpegLocal.BuildDate, cancellationToken));

        return string.Join(Environment.NewLine, lines);
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("YTDownloaderTool/1.0");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    private static async Task<(string Version, DateTime BuildDate)> GetYtDlpLocalInfoAsync(CancellationToken cancellationToken)
    {
        var output = await RunToolAsync(AppPaths.YtDlpPath, "--version", cancellationToken);
        var version = output.Trim();

        if (DateTime.TryParseExact(version, "yyyy.MM.dd", CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var date))
            return (version, date);

        var timestamp = File.Exists(AppPaths.YtDlpPath)
            ? File.GetLastWriteTimeUtc(AppPaths.YtDlpPath)
            : DateTime.MinValue;
        return (string.IsNullOrWhiteSpace(version) ? "Unavailable" : version, timestamp);
    }

    private static async Task<(string Version, DateTime BuildDate)> GetFfmpegLocalInfoAsync(CancellationToken cancellationToken)
    {
        var output = await RunToolAsync(AppPaths.FfmpegPath, "-version", cancellationToken);
        var firstLine = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault() ?? "Unavailable";
        var version = firstLine.StartsWith("ffmpeg version ", StringComparison.OrdinalIgnoreCase)
            ? firstLine["ffmpeg version ".Length..].Split(' ', StringSplitOptions.RemoveEmptyEntries)[0]
            : firstLine;
        var timestamp = File.Exists(AppPaths.FfmpegPath)
            ? File.GetLastWriteTimeUtc(AppPaths.FfmpegPath)
            : DateTime.MinValue;

        return (version, timestamp);
    }

    private static async Task<string> RunToolAsync(string fileName, string arguments, CancellationToken cancellationToken)
    {
        if (!File.Exists(fileName))
            return string.Empty;

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(8));

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = fileName,
                WorkingDirectory = AppPaths.ToolsDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            startInfo.ArgumentList.Add(arguments);

            using var process = Process.Start(startInfo);
            if (process is null)
                return string.Empty;

            var stdoutTask = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var stderrTask = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);

            var output = await stdoutTask;
            if (string.IsNullOrWhiteSpace(output))
                output = await stderrTask;

            return process.ExitCode == 0 ? output.Trim() : string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    private static async Task<string> GetLatestReleaseInfoAsync(
        string apiUrl,
        DateTime installedBuildDate,
        CancellationToken cancellationToken)
    {
        try
        {
            using var response = await HttpClient.GetAsync(apiUrl, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
            var root = document.RootElement;

            var tag = root.TryGetProperty("tag_name", out var tagElement)
                ? tagElement.GetString() ?? "Unknown"
                : "Unknown";
            var publishedText = root.TryGetProperty("published_at", out var dateElement)
                ? dateElement.GetString()
                : null;

            if (!DateTime.TryParse(publishedText, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var publishedDate))
                return $"Latest GitHub release: {tag}; release date unavailable.";

            var difference = installedBuildDate == DateTime.MinValue
                ? (int?)null
                : (publishedDate.Date - installedBuildDate.Date).Days;
            var comparison = difference is null
                ? "Could not compare with the installed build date."
                : difference > 0
                    ? $"Your installed build is {difference} days older."
                    : difference < 0
                        ? $"Your installed build is {Math.Abs(difference.Value)} days newer."
                        : "Your installed build date matches the latest release date.";

            return $"Latest GitHub version: {tag}\nLatest release date: {FormatDate(publishedDate)} ({GetAgeText(publishedDate)})\n{comparison}";
        }
        catch
        {
            return "Latest GitHub version: Could not check GitHub right now.";
        }
    }

    private static string FormatDate(DateTime date) =>
        date == DateTime.MinValue ? "Unknown" : date.ToLocalTime().ToString("yyyy-MM-dd");

    private static string GetAgeText(DateTime date)
    {
        if (date == DateTime.MinValue)
            return "age unknown";

        var days = Math.Max(0, (DateTime.UtcNow.Date - date.Date).Days);
        return $"{days} days ago";
    }
}
