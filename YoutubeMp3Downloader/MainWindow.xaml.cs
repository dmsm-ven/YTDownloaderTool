using System.Windows;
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
}
