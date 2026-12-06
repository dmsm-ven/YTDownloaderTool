using System.IO;
using System.Windows;
using YoutubeMp3Downloader.Services;
using YoutubeMp3Downloader.ViewModels;

namespace YoutubeMp3Downloader;

public partial class App : Application
{
    private void Application_Startup(object sender, StartupEventArgs e)
    {
        if (!File.Exists(AppPaths.YtDlpPath))
        {
            MessageBox.Show(
                $"Не найден yt-dlp.exe.\n\nОжидаемый путь:\n{AppPaths.YtDlpPath}\n\nПроверьте расположение файла и запустите приложение повторно.",
                "Не найдена утилита yt-dlp",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown();
            return;
        }

        var window = new MainWindow
        {
            DataContext = new MainViewModel(
                new YtDlpService(),
                new ClipboardService())
        };

        MainWindow = window;
        window.Show();
    }
}
