using Microsoft.Win32;
using System.IO;

namespace YoutubeMp3Downloader.Services;

public static class ProtocolRegistrationService
{
    public const string ProtocolName = "youtube-downloader-pv";

    public static void Register()
    {
        var command = BuildCommandLine();

        using var protocolKey = Registry.CurrentUser.CreateSubKey(
            $@"Software\Classes\{ProtocolName}")
            ?? throw new InvalidOperationException("Не удалось создать ключ протокола в реестре.");

        protocolKey.SetValue(string.Empty, "URL:YouTube Downloader Protocol");
        protocolKey.SetValue("URL Protocol", string.Empty);

        using var commandKey = protocolKey.CreateSubKey(@"shell\open\command")
            ?? throw new InvalidOperationException("Не удалось создать команду запуска протокола.");

        commandKey.SetValue(string.Empty, command, RegistryValueKind.String);
    }

    private static string BuildCommandLine()
    {
        var processPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(processPath) &&
            Path.GetFileNameWithoutExtension(processPath).Equals(
                "YoutubeMp3Downloader", StringComparison.OrdinalIgnoreCase))
        {
            return $"\\"{ processPath}\\" \\" % 1\\"";
        }

        // Fallback для запуска через dotnet (например, в режиме разработки).
        var appHostPath = Path.Combine(AppContext.BaseDirectory, "YoutubeMp3Downloader.exe");
        if (File.Exists(appHostPath))
            return $"\\"{ appHostPath}\\" \\" % 1\\"";

        var entryAssemblyPath = System.Reflection.Assembly.GetEntryAssembly()?.Location;
        if (!string.IsNullOrWhiteSpace(entryAssemblyPath) && File.Exists(entryAssemblyPath))
        {
            var dotnetPath = processPath ?? "dotnet";
            return $"\\"{ dotnetPath}\\" \\"{ entryAssemblyPath}\\" \\" % 1\\"";
        }

        throw new InvalidOperationException(
            "Не удалось определить путь к исполняемому файлу приложения для регистрации протокола.");
    }
}
