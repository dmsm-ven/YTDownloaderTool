using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace YoutubeMp3Downloader.Services;

public sealed class YtDlpService
{
    private const string DownloadProgressPrefix = "YT-DLP-DOWNLOAD:";
    private const string FinalFilePathPrefix = "YT-DLP-FINAL-PATH:";
    private static readonly Regex ProgressRegex =
        new(@"(?<percent>\d{1,3}(?:\.\d+)?)%", RegexOptions.Compiled);

    public async Task<string> GetVideoTitleAsync(string url, CancellationToken cancellationToken)
    {
        var startInfo = CreateStartInfo();
        startInfo.ArgumentList.Add("--dump-single-json");
        startInfo.ArgumentList.Add("--skip-download");
        startInfo.ArgumentList.Add("--ignore-no-formats-error");
        startInfo.ArgumentList.Add("--no-warnings");
        startInfo.ArgumentList.Add("--no-playlist");
        startInfo.ArgumentList.Add(url);

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        var stdoutTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var stderrTask = process.StandardError.ReadToEndAsync(cancellationToken);

        try
        {
            await process.WaitForExitAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            TryKillProcess(process);
            throw;
        }

        var stdout = await stdoutTask;
        var stderr = await stderrTask;

        if (process.ExitCode != 0)
            throw new InvalidOperationException(GetUsefulError(stderr, stdout));

        try
        {
            using var document = JsonDocument.Parse(stdout);
            if (document.RootElement.TryGetProperty("title", out var titleElement))
            {
                var title = titleElement.GetString();
                if (!string.IsNullOrWhiteSpace(title))
                    return title;
            }
        }
        catch (JsonException)
        {
            // Return a clear error below if yt-dlp did not produce the expected JSON.
        }

        throw new InvalidOperationException(
            string.IsNullOrWhiteSpace(stderr)
                ? "Could not retrieve the video title. Please check the URL."
                : GetUsefulError(stderr, stdout));
    }

    public async Task<string> DownloadMp3Async(
        string url,
        IProgress<(double? Percent, string Message, bool IsIndeterminate)> progress,
        CancellationToken cancellationToken)
    {
        try
        {
            // Prefer an unauthenticated request. YouTube cookies are only used
            // when YouTube explicitly requires the user to sign in.
            return await DownloadMp3AttemptAsync(url, progress, cancellationToken, useCookies: false);
        }
        catch (InvalidOperationException ex) when (
            File.Exists(AppPaths.CookiesPath) && IsBotCheckError(ex.Message))
        {
            progress.Report((null, "YouTube requires authentication. Retrying with saved cookies...", true));
            return await DownloadMp3AttemptAsync(url, progress, cancellationToken, useCookies: true);
        }
    }

    private async Task<string> DownloadMp3AttemptAsync(
        string url,
        IProgress<(double? Percent, string Message, bool IsIndeterminate)> progress,
        CancellationToken cancellationToken,
        bool useCookies)
    {
        Directory.CreateDirectory(AppPaths.DownloadsDirectory);

        var startInfo = CreateStartInfo(useCookies);
        startInfo.ArgumentList.Add("--extract-audio");
        startInfo.ArgumentList.Add("--audio-format");
        startInfo.ArgumentList.Add("mp3");
        startInfo.ArgumentList.Add("--audio-quality");
        startInfo.ArgumentList.Add("0");
        startInfo.ArgumentList.Add("--newline");
        startInfo.ArgumentList.Add("--no-colors");
        startInfo.ArgumentList.Add("--no-playlist");
        startInfo.ArgumentList.Add("--progress");
        startInfo.ArgumentList.Add("--progress-template");
        startInfo.ArgumentList.Add(
            $"download:{DownloadProgressPrefix} %(progress._percent_str)s|%(progress._speed_str)s|%(progress._eta_str)s");
        startInfo.ArgumentList.Add("--print");
        startInfo.ArgumentList.Add($"after_move:{FinalFilePathPrefix}%(filepath)s");
        startInfo.ArgumentList.Add("--ffmpeg-location");
        startInfo.ArgumentList.Add(AppPaths.ToolsDirectory);
        startInfo.ArgumentList.Add("-P");
        startInfo.ArgumentList.Add(AppPaths.DownloadsDirectory);
        startInfo.ArgumentList.Add("-o");
        startInfo.ArgumentList.Add("%(title)s.%(ext)s");
        startInfo.ArgumentList.Add(url);

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        var stdout = new StringBuilder();
        var stderr = new StringBuilder();
        var stdoutTask = ReadOutputAsync(process.StandardOutput, progress, cancellationToken, stdout);
        var stderrTask = ReadOutputAsync(process.StandardError, progress, cancellationToken, stderr);

        try
        {
            await process.WaitForExitAsync(cancellationToken);
            await Task.WhenAll(stdoutTask, stderrTask);
        }
        catch (OperationCanceledException)
        {
            TryKillProcess(process);
            throw;
        }

        if (process.ExitCode != 0)
            throw new InvalidOperationException(
                GetUsefulError(stderr.ToString(),
                    GetUsefulError(stdout.ToString(),
                        $"Could not download audio. Check that the video is available and FFmpeg is present in {AppPaths.ToolsDirectory}.")));

        var finalFilePath = await stdoutTask ?? await stderrTask;
        if (string.IsNullOrWhiteSpace(finalFilePath))
            throw new InvalidOperationException(
                "The download completed, but yt-dlp did not return the path to the final MP3 file.");

        return finalFilePath;
    }

    private static async Task<string?> ReadOutputAsync(
        StreamReader reader,
        IProgress<(double? Percent, string Message, bool IsIndeterminate)> progress,
        CancellationToken cancellationToken,
        StringBuilder? capturedOutput = null)
    {
        string? finalFilePath = null;

        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            capturedOutput?.AppendLine(line);

            var filePathIndex = line.IndexOf(FinalFilePathPrefix, StringComparison.Ordinal);
            if (filePathIndex >= 0)
            {
                finalFilePath = line[(filePathIndex + FinalFilePathPrefix.Length)..].Trim().Trim('"');
                continue;
            }

            var progressIndex = line.IndexOf(DownloadProgressPrefix, StringComparison.Ordinal);
            if (progressIndex >= 0)
            {
                ReportDownloadProgress(line[(progressIndex + DownloadProgressPrefix.Length)..], progress);
                continue;
            }

            if (line.Contains("[ExtractAudio]", StringComparison.OrdinalIgnoreCase) ||
                line.Contains("Post-process", StringComparison.OrdinalIgnoreCase))
            {
                progress.Report((null, "Converting audio to MP3...", true));
            }
            else if (line.Contains("Deleting original file", StringComparison.OrdinalIgnoreCase))
            {
                progress.Report((null, "Finishing up...", true));
            }
        }

        return finalFilePath;
    }

    private static void ReportDownloadProgress(
        string progressData,
        IProgress<(double? Percent, string Message, bool IsIndeterminate)> progress)
    {
        var fields = progressData.Split('|');
        var percentMatch = ProgressRegex.Match(fields[0]);

        if (!percentMatch.Success ||
            !double.TryParse(
                percentMatch.Groups["percent"].Value,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out var percent))
        {
            return;
        }

        var details = new List<string> { "Downloading audio..." };

        if (fields.Length > 1 && !string.IsNullOrWhiteSpace(fields[1]) &&
            fields[1].Trim() != "未知")
        {
            details.Add(fields[1].Trim().TrimEnd('%'));
        }

        progress.Report((Math.Clamp(percent, 0, 100), string.Join(" · ", details), false));
    }

    private static void TryKillProcess(Process process)
    {
        try
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: true);
        }
        catch
        {
            // The process may have exited between the check and the Kill call.
        }
    }

    private static ProcessStartInfo CreateStartInfo(bool useCookies = false)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = AppPaths.YtDlpPath,
            WorkingDirectory = AppPaths.ToolsDirectory,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
            StandardErrorEncoding = System.Text.Encoding.UTF8
        };

        // YouTube's current player checks require yt-dlp's EJS challenge scripts.
        // Deno must be installed separately and available on PATH.
        startInfo.ArgumentList.Add("--remote-components");
        startInfo.ArgumentList.Add("ejs:github");

        // Cookies are optional and remain outside the repository.
        if (useCookies && File.Exists(AppPaths.CookiesPath))
        {
            startInfo.ArgumentList.Add("--cookies");
            startInfo.ArgumentList.Add(AppPaths.CookiesPath);
        }

        return startInfo;
    }

    private static bool IsBotCheckError(string message) =>
        message.Contains("not a bot", StringComparison.OrdinalIgnoreCase) ||
        message.Contains("sign in to confirm", StringComparison.OrdinalIgnoreCase) ||
        message.Contains("confirm you're not a bot", StringComparison.OrdinalIgnoreCase);

    private static string GetUsefulError(string stderr, string stdout)
    {
        var message = string.IsNullOrWhiteSpace(stderr) ? stdout : stderr;
        var lines = message.Split(Environment.NewLine,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return lines.LastOrDefault() ?? "yt-dlp exited with an error.";
    }
}
