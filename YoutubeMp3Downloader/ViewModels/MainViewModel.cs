using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using YoutubeMp3Downloader.Services;

namespace YoutubeMp3Downloader.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly YtDlpService _ytDlpService;
    private readonly ClipboardService _clipboardService;
    private CancellationTokenSource? _metadataCts;
    private CancellationTokenSource? _downloadCts;
    private bool _autoDownloadOnNextMetadata;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanDownload))]
    private string videoUrl = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanDownload))]
    private string videoTitle = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanDownload))]
    private bool isBusy;

    [ObservableProperty]
    private bool isProgressIndeterminate;

    [ObservableProperty]
    private double progressValue;

    [ObservableProperty]
    private string progressText = string.Empty;

    [ObservableProperty]
    private string statusText = "Paste a YouTube video URL.";

    public bool CanDownload =>
        !IsBusy &&
        !string.IsNullOrWhiteSpace(VideoTitle) &&
        VideoInputParser.TryNormalizeYouTubeUrl(VideoUrl, out _);

    public MainViewModel(YtDlpService ytDlpService, ClipboardService clipboardService)
    {
        _ytDlpService = ytDlpService;
        _clipboardService = clipboardService;

        PropertyChanged += OnViewModelPropertyChanged;
    }

    public Task InitializeAsync(string? startupArgument = null)
    {
        if (VideoInputParser.TryParseArgument(startupArgument, out var startupUrl))
        {
            _autoDownloadOnNextMetadata =
                startupArgument!.StartsWith("youtube-downloader-pv:", StringComparison.OrdinalIgnoreCase);
            VideoUrl = startupUrl;
            return Task.CompletedTask;
        }

        var clipboardText = _clipboardService.GetText();
        if (VideoInputParser.TryNormalizeYouTubeUrl(clipboardText, out var clipboardUrl))
            VideoUrl = clipboardUrl;

        return Task.CompletedTask;
    }

    partial void OnVideoUrlChanged(string value)
    {
        var autoDownload = _autoDownloadOnNextMetadata;
        _autoDownloadOnNextMetadata = false;
        _ = LoadVideoInfoDebouncedAsync(value, autoDownload);
    }

    private async Task LoadVideoInfoDebouncedAsync(string url, bool autoDownload = false)
    {
        _metadataCts?.Cancel();
        _metadataCts?.Dispose();
        _metadataCts = new CancellationTokenSource();
        var token = _metadataCts.Token;

        VideoTitle = string.Empty;
        ProgressValue = 0;
        ProgressText = string.Empty;

        if (!VideoInputParser.TryNormalizeYouTubeUrl(url, out var normalizedUrl))
        {
            IsBusy = false;
            IsProgressIndeterminate = false;
            StatusText = string.IsNullOrWhiteSpace(url)
                ? "Paste a YouTube video URL."
                : "Enter a valid YouTube URL or video ID.";
            return;
        }

        if (normalizedUrl != url)
        {
            // Preserve the auto-download flag when the URL is normalized.
            _autoDownloadOnNextMetadata = autoDownload;
            VideoUrl = normalizedUrl;
            return;
        }

        IsBusy = true;
        IsProgressIndeterminate = true;
        StatusText = "Getting video information...";

        try
        {
            await Task.Delay(450, token);
            var title = await _ytDlpService.GetVideoTitleAsync(normalizedUrl, token);

            if (token.IsCancellationRequested || normalizedUrl != VideoUrl)
                return;

            VideoTitle = title;
            StatusText = "Video is ready to download.";

            if (autoDownload)
            {
                // Auto-download is enabled only for URL protocol launches.
                IsBusy = false;
                await DownloadMp3Async();
            }
        }
        catch (OperationCanceledException)
        {
            // The URL changed, so this request is no longer relevant.
        }
        catch (Exception ex)
        {
            if (token.IsCancellationRequested)
                return;

            VideoTitle = string.Empty;
            StatusText = $"Failed to get video information: {ex.Message}";
        }
        finally
        {
            if (!token.IsCancellationRequested)
            {
                IsBusy = false;
                IsProgressIndeterminate = false;
            }
        }
    }

    [RelayCommand]
    private void PasteUrl()
    {
        var text = _clipboardService.GetText();
        if (!string.IsNullOrWhiteSpace(text))
            VideoUrl = text;
    }

    [RelayCommand]
    private void CopyStatusText()
    {
        if (!string.IsNullOrWhiteSpace(StatusText))
            Clipboard.SetText(StatusText);
    }

    [RelayCommand]
    private async Task DownloadMp3Async()
    {
        if (!CanDownload)
            return;

        _downloadCts?.Dispose();
        _downloadCts = new CancellationTokenSource();

        IsBusy = true;
        ProgressValue = 0;
        ProgressText = string.Empty;
        IsProgressIndeterminate = true;
        StatusText = "Preparing download...";

        var progress = new Progress<(double? Percent, string Message, bool IsIndeterminate)>(report =>
        {
            if (report.Percent is not null)
                ProgressValue = report.Percent.Value;

            IsProgressIndeterminate = report.IsIndeterminate;
            ProgressText = report.Percent is null
                ? string.Empty
                : $"{report.Percent:0}%";
            StatusText = report.Message;
        });

        try
        {
            var downloadedFilePath = await _ytDlpService.DownloadMp3Async(
                VideoUrl.Trim(), progress, _downloadCts.Token);

            ProgressValue = 100;
            ProgressText = "100%";
            IsProgressIndeterminate = false;
            StatusText = "Done! The file has been saved to your Downloads folder.";

            OpenDownloadedFileInExplorer(downloadedFilePath);

            MessageBox.Show(
                $"Download completed.\n\nFile: {Path.GetFileName(downloadedFilePath)}\nFolder: {AppPaths.DownloadsDirectory}",
                "Download Completed",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (OperationCanceledException)
        {
            StatusText = "Download canceled.";
        }
        catch (Exception ex)
        {
            StatusText = $"Download error: {ex.Message}";
            MessageBox.Show(ex.Message, "Download Error",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
            IsProgressIndeterminate = false;
        }
    }

    private static void OpenDownloadedFileInExplorer(string filePath)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "explorer.exe",
            UseShellExecute = true
        };

        startInfo.ArgumentList.Add(File.Exists(filePath)
            ? $"/select,{filePath}"
            : AppPaths.DownloadsDirectory);

        Process.Start(startInfo);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IsBusy) or nameof(VideoTitle) or nameof(VideoUrl))
            OnPropertyChanged(nameof(CanDownload));
    }
}
