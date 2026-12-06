using System.IO;
using System.Windows;
using YoutubeMp3Downloader.Services;
using YoutubeMp3Downloader.ViewModels;

namespace YoutubeMp3Downloader;

public partial class App : Application
{
    private async void Application_Startup(object sender, StartupEventArgs e)
    {
        try
        {
            ProtocolRegistrationService.Register();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Could not register the {ProtocolRegistrationService.ProtocolName} protocol:\n\n{ex.Message}",
                "Protocol Registration",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }

        if (!File.Exists(AppPaths.YtDlpPath))
        {
            MessageBox.Show(
                $"yt-dlp.exe was not found.\n\nExpected location:\n{AppPaths.YtDlpPath}\n\nCheck the file location and restart the application.",
                "yt-dlp Not Found",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown();
            return;
        }

        try
        {
            var updateWarnings = await ToolVersionChecker.GetWarningsAsync();
            if (!string.IsNullOrWhiteSpace(updateWarnings))
            {
                MessageBox.Show(
                    updateWarnings,
                    "Tool Updates Recommended",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }
        catch
        {
            // Update checks are best-effort and must not block startup.
        }

        var window = new MainWindow(e.Args.FirstOrDefault())
        {
            DataContext = new MainViewModel(
                new YtDlpService(),
                new ClipboardService())
        };

        MainWindow = window;
        window.Show();
    }
}
