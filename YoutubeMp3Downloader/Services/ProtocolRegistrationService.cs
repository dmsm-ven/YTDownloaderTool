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
            ?? throw new InvalidOperationException("Could not create the protocol registry key.");

        protocolKey.SetValue(string.Empty, "URL:YouTube Downloader Protocol");
        protocolKey.SetValue("URL Protocol", string.Empty);

        using var commandKey = protocolKey.CreateSubKey(@"shell\open\command")
            ?? throw new InvalidOperationException("Could not create the protocol launch command.");

        commandKey.SetValue(string.Empty, command, RegistryValueKind.String);
    }

    private static string BuildCommandLine()
    {
        var processPath = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(processPath) &&
            Path.GetFileNameWithoutExtension(processPath).Equals(
                "YoutubeMp3Downloader", StringComparison.OrdinalIgnoreCase))
        {
            return "\"" + processPath + "\" \"%1\"";
        }

        // Fallback for launching through dotnet (for example, during development).
        var appHostPath = Path.Combine(AppContext.BaseDirectory, "YoutubeMp3Downloader.exe");
        if (File.Exists(appHostPath))
            return "\"" + appHostPath + "\" \"%1\"";

        var entryAssemblyPath = System.Reflection.Assembly.GetEntryAssembly()?.Location;
        if (!string.IsNullOrWhiteSpace(entryAssemblyPath) && File.Exists(entryAssemblyPath))
        {
            var dotnetPath = processPath ?? "dotnet";
            return "\"" + dotnetPath + "\" \"" + entryAssemblyPath + "\" \"%1\"";
        }

        throw new InvalidOperationException(
            "Could not determine the application executable path for protocol registration.");
    }
}
