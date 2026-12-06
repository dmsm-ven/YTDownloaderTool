using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace YoutubeMp3Downloader.Services;

public sealed class YtDlpService
{
    private static readonly Regex ProgressRegex =
        new(@"(?<percent>\d{1,3}(?:\.\d+)?)%", RegexOptions.Compiled);

    public async Task<string> GetVideoTitleAsync(string url, CancellationToken cancellationToken)
    {
        var startInfo = CreateStartInfo();
        startInfo.ArgumentList.Add("--dump-single-json");
        startInfo.ArgumentList.Add("--skip-download");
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
            try
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
            }
            catch
            {
                // Процесс мог завершиться между проверкой и вызовом Kill.
            }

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
            // Ниже вернём понятную ошибку, если yt-dlp не выдал ожидаемый JSON.
        }

        throw new InvalidOperationException("Не удалось получить название видео. Проверьте ссылку.");
    }

    public async Task DownloadMp3Async(
        string url,
        IProgress<(double? Percent, string Message)> progress,
        CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(AppPaths.DownloadsDirectory);

        var startInfo = CreateStartInfo();
        startInfo.ArgumentList.Add("--extract-audio");
        startInfo.ArgumentList.Add("--audio-format");
        startInfo.ArgumentList.Add("mp3");
        startInfo.ArgumentList.Add("--audio-quality");
        startInfo.ArgumentList.Add("0");
        startInfo.ArgumentList.Add("--newline");
        startInfo.ArgumentList.Add("--no-colors");
        startInfo.ArgumentList.Add("--no-playlist");
        startInfo.ArgumentList.Add("--progress");
        startInfo.ArgumentList.Add("--ffmpeg-location");
        startInfo.ArgumentList.Add(AppPaths.ToolsDirectory);
        startInfo.ArgumentList.Add("-P");
        startInfo.ArgumentList.Add(AppPaths.DownloadsDirectory);
        startInfo.ArgumentList.Add("-o");
        startInfo.ArgumentList.Add("%(title)s.%(ext)s");
        startInfo.ArgumentList.Add(url);

        using var process = new Process { StartInfo = startInfo };
        process.Start();

        var outputTask = ReadOutputAsync(process.StandardOutput, progress, cancellationToken);
        var errorTask = ReadOutputAsync(process.StandardError, progress, cancellationToken);

        try
        {
            await process.WaitForExitAsync(cancellationToken);
            await Task.WhenAll(outputTask, errorTask);
        }
        catch (OperationCanceledException)
        {
            try
            {
                if (!process.HasExited)
                    process.Kill(entireProcessTree: true);
            }
            catch
            {
                // Процесс мог завершиться между проверкой и вызовом Kill.
            }

            throw;
        }

        if (process.ExitCode != 0)
            throw new InvalidOperationException($"Не удалось скачать аудио. Проверьте доступность видео и наличие FFmpeg в {AppPaths.ToolsDirectory}.");
    }

    private static async Task ReadOutputAsync(
        StreamReader reader,
        IProgress<(double? Percent, string Message)> progress,
        CancellationToken cancellationToken)
    {
        while (await reader.ReadLineAsync(cancellationToken) is { } line)
        {
            var match = ProgressRegex.Match(line);
            if (match.Success &&
                double.TryParse(match.Groups["percent"].Value,
                    System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out var percent))
            {
                progress.Report((Math.Clamp(percent, 0, 100), "Загрузка аудио..."));
            }
            else if (line.Contains("ExtractAudio", StringComparison.OrdinalIgnoreCase) ||
                     line.Contains("Destination", StringComparison.OrdinalIgnoreCase) ||
                     line.Contains("Post-process", StringComparison.OrdinalIgnoreCase))
            {
                progress.Report((null, "Обработка аудио..."));
            }
        }
    }

    private static ProcessStartInfo CreateStartInfo() => new()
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

    private static string GetUsefulError(string stderr, string stdout)
    {
        var message = string.IsNullOrWhiteSpace(stderr) ? stdout : stderr;
        var lines = message.Split(Environment.NewLine,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return lines.LastOrDefault() ?? "yt-dlp завершился с ошибкой.";
    }
}
