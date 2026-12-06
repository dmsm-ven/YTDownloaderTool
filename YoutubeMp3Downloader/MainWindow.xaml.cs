using System.Windows;
using YoutubeMp3Downloader.Services;
using YoutubeMp3Downloader.ViewModels;

namespace YoutubeMp3Downloader;

public partial class MainWindow : Window
{
    private readonly string? _startupArgument;

    public MainWindow(string? startupArgument = null)
    {
        _startupArgument = startupArgument;
        InitializeComponent();
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
            await viewModel.InitializeAsync(_startupArgument);
    }

    private async void VersionInfoButton_Click(object sender, RoutedEventArgs e)
    {
        var button = (System.Windows.Controls.Button)sender;
        button.IsEnabled = false;

        try
        {
            var info = await VersionInfoService.GetInfoAsync();
            MessageBox.Show(
                this,
                info,
                "About / Version Information",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                this,
                $"Could not retrieve version information.\n\n{ex.Message}",
                "Version Information",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        finally
        {
            button.IsEnabled = true;
        }
    }
}
