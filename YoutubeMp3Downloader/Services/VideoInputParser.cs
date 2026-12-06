using System.Text.RegularExpressions;

namespace YoutubeMp3Downloader.Services;

public static class VideoInputParser
{
    private const string ProtocolPrefix = "youtube-downloader-pv:";
    private static readonly Regex VideoIdRegex =
        new(@"^[A-Za-z0-9_-]{11}$", RegexOptions.Compiled);

    public static bool TryParseArgument(string? argument, out string youtubeUrl)
    {
        youtubeUrl = string.Empty;
        if (string.IsNullOrWhiteSpace(argument))
            return false;

        var value = argument.Trim();

        if (value.StartsWith(ProtocolPrefix, StringComparison.OrdinalIgnoreCase))
        {
            value = value[ProtocolPrefix.Length..].Trim();
            value = Uri.UnescapeDataString(value);

            // Поддерживаем оба варианта:
            // youtube-downloader-pv://www.youtube.com/watch?v=VIDEO_ID
            // youtube-downloader-pv:https%3A%2F%2Fwww.youtube.com%2Fwatch%3Fv%3DVIDEO_ID
            if (value.StartsWith("//", StringComparison.Ordinal))
                value = value[2..];

            if (TryNormalizeYouTubeUrl(value, out youtubeUrl))
                return true;

            if (value.StartsWith("youtube.com/", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("www.youtube.com/", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("youtu.be/", StringComparison.OrdinalIgnoreCase))
            {
                if (TryNormalizeYouTubeUrl($"https://{value}", out youtubeUrl))
                    return true;
            }

            return TryNormalizeVideoId(value, out youtubeUrl);
        }

        if (TryNormalizeYouTubeUrl(value, out youtubeUrl))
            return true;

        return TryNormalizeVideoId(value, out youtubeUrl);
    }

    public static bool TryNormalizeYouTubeUrl(string? value, out string youtubeUrl)
    {
        youtubeUrl = string.Empty;
        if (!Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri))
            return false;

        var host = uri.Host.ToLowerInvariant();
        var isYouTubeHost =
            host == "youtube.com" ||
            host.EndsWith(".youtube.com", StringComparison.Ordinal) ||
            host == "youtu.be" ||
            host == "www.youtube-nocookie.com";

        if (uri.Scheme is not ("http" or "https") || !isYouTubeHost)
            return false;

        youtubeUrl = uri.ToString();
        return true;
    }

    private static bool TryNormalizeVideoId(string value, out string youtubeUrl)
    {
        youtubeUrl = string.Empty;
        value = value.Trim();

        if (!VideoIdRegex.IsMatch(value))
            return false;

        youtubeUrl = $"https://www.youtube.com/watch?v={value}";
        return true;
    }
}
