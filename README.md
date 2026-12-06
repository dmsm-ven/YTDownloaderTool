# YouTube MP3 Downloader

Простое WPF-приложение для Windows на .NET 10, C# и CommunityToolkit.Mvvm.

## Требования

- Windows 10/11 x64
- .NET 10 SDK (для сборки) или .NET 10 Desktop Runtime (для запуска опубликованной framework-dependent версии)
- `yt-dlp.exe` по умолчанию: `C:\\Tools\\yt-dlp\\yt-dlp.exe`
- `ffmpeg.exe` и `ffprobe.exe` в той же папке `C:\\Tools\\yt-dlp\\`

При запуске приложение проверяет наличие `yt-dlp.exe`. Если файл не найден, выводится сообщение об ошибке и приложение закрывается.

## Сборка

Откройте `YoutubeMp3Downloader.slnx` в Visual Studio 2026 с установленной поддержкой .NET 10 и WPF, либо выполните:

```powershell
dotnet restore
dotnet build -c Release
```

## Работа приложения

1. При старте проверяется аргумент командной строки. Если передан YouTube URL или ID видео, он используется автоматически.
2. Если аргумент не передан, проверяется буфер обмена. Если в нём находится ссылка YouTube, она подставляется автоматически.
3. После ввода ссылки или ID приложение получает название видео.
4. Нажмите «Скачать MP3».
5. Файл сохраняется в `%USERPROFILE%\\Downloads`. После успешной загрузки Проводник открывает эту папку и выделяет созданный MP3-файл.

## Запуск через URL-протокол

При каждом запуске приложение регистрирует пользовательский протокол `youtube-downloader-pv:` в разделе реестра:

`HKEY_CURRENT_USER\\Software\\Classes\\youtube-downloader-pv`

Администраторские права для регистрации не требуются.

Поддерживаемые примеры:

```text
youtube-downloader-pv://www.youtube.com/watch?v=VIDEO_ID
youtube-downloader-pv://youtu.be/VIDEO_ID
youtube-downloader-pv:VIDEO_ID
youtube-downloader-pv:https%3A%2F%2Fwww.youtube.com%2Fwatch%3Fv%3DVIDEO_ID
```

Также приложение принимает обычную ссылку YouTube или ID видео в качестве аргумента командной строки. Для вызова из браузера можно использовать зарегистрированный URL-протокол; JavaScript-обработчик будет описан отдельно.

Путь к yt-dlp задан в `Services/AppPaths.cs`. FFmpeg передаётся yt-dlp через `--ffmpeg-location`.

## Примечание

Приложение использует `yt-dlp` как отдельный процесс, не содержит встроенного загрузчика. Используйте его только для контента, который вы вправе скачивать, с учётом условий YouTube и прав правообладателей.
