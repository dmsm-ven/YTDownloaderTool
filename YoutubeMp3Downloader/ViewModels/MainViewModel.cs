using System.ComponentModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using YoutubeMp3Downloader.Services;

namespace YoutubeMp3Downloader.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly YtDlpService _ytDlpService;
    private readonly ClipboardService _clipboardService;
    private CancellationTokenSource? _metadataCts;
    private CancellationTokenSource? _downloadCts;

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
    private string statusText = "Вставьте ссылку на видео YouTube.";

    public bool CanDownload =>
        !IsBusy &&
        !string.IsNullOrWhiteSpace(VideoTitle) &&
        IsYouTubeUrl(VideoUrl);

    public MainViewModel(YtDlpService ytDlpService, ClipboardService clipboardService)
    {
        _ytDlpService = ytDlpService;
        _clipboardService = clipboardService;

        PropertyChanged += OnViewModelPropertyChanged;
    }

    public Task InitializeAsync()
    {
        var clipboardText = _clipboardService.GetText();
        if (IsYouTubeUrl(clipboardText))
            VideoUrl = clipboardText!;

        return Task.CompletedTask;
    }

    partial void OnVideoUrlChanged(string value)
    {
        _ = LoadVideoInfoDebouncedAsync(value);
    }

    private async Task LoadVideoInfoDebouncedAsync(string url)
    {
        _metadataCts?.Cancel();
        _metadataCts?.Dispose();
        _metadataCts = new CancellationTokenSource();
        var token = _metadataCts.Token;

        VideoTitle = string.Empty;
        ProgressValue = 0;
        ProgressText = string.Empty;

        if (!IsYouTubeUrl(url))
        {
            IsBusy = false;
            IsProgressIndeterminate = false;
            StatusText = string.IsNullOrWhiteSpace(url)
                ? "Вставьте ссылку на видео YouTube."
                : "Введите корректную ссылку YouTube.";
            return;
        }

        // Показываем индикатор сразу, включая время debounce и получение Title.
        IsBusy = true;
        IsProgressIndeterminate = true;
        StatusText = "Получение информации о видео...";

        try
        {
            await Task.Delay(450, token);
            var title = await _ytDlpService.GetVideoTitleAsync(url.Trim(), token);

            if (token.IsCancellationRequested || url != VideoUrl)
                return;

            VideoTitle = title;
            StatusText = "Видео готово к скачиванию.";
        }
        catch (OperationCanceledException)
        {
            // Пользователь изменил ссылку — старый запрос больше не актуален.
        }
        catch (Exception ex)
        {
            if (token.IsCancellationRequested)
                return;

            VideoTitle = string.Empty;
            StatusText = $"Не удалось получить видео: {ex.Message}";
        }
        finally
        {
            // Не сбрасываем состояние, если уже выполняется запрос для новой ссылки.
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
        StatusText = "Подготовка скачивания...";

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
            await _ytDlpService.DownloadMp3Async(
                VideoUrl.Trim(), progress, _downloadCts.Token);

            ProgressValue = 100;
            ProgressText = "100%";
            IsProgressIndeterminate = false;
            StatusText = "Готово! Файл сохранён в папке «Загрузки».";
            MessageBox.Show(
                $"Скачивание завершено.\n\nПапка: {AppPaths.DownloadsDirectory}",
                "Готово",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (OperationCanceledException)
        {
            StatusText = "Скачивание отменено.";
        }
        catch (Exception ex)
        {
            StatusText = $"Ошибка скачивания: {ex.Message}";
            MessageBox.Show(ex.Message, "Ошибка скачивания",
                MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            IsBusy = false;
            IsProgressIndeterminate = false;
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(IsBusy) or nameof(VideoTitle) or nameof(VideoUrl))
            OnPropertyChanged(nameof(CanDownload));
    }

    private static bool IsYouTubeUrl(string? value)
    {
        if (!Uri.TryCreate(value?.Trim(), UriKind.Absolute, out var uri))
            return false;

        var host = uri.Host.ToLowerInvariant();
        return uri.Scheme is "http" or "https" &&
               (host == "youtube.com" ||
                host.EndsWith(".youtube.com", StringComparison.Ordinal) ||
                host == "youtu.be" ||
                host == "www.youtube-nocookie.com");
    }
}
