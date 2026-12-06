using System.Windows;
using YoutubeMp3Downloader.ViewModels;

namespace YoutubeMp3Downloader;

public partial class MainWindow : Window
{
    private string? _startupArgument;

    public MainWindow()
    {
        InitializeComponent();
    }

    public void SetStartupArgument(string argument)
    {
        _startupArgument = argument;
        if (IsLoaded && DataContext is MainViewModel viewModel)
            _ = viewModel.InitializeAsync(_startupArgument);
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel viewModel)
            await viewModel.InitializeAsync(_startupArgument);
    }
}
