# YouTube MP3 Downloader

Windows WPF app (.NET 10) that downloads YouTube audio as MP3 using yt-dlp and FFmpeg.

## Requirements

- Windows 10/11 x64
- .NET 10 Desktop Runtime
- `yt-dlp.exe`, `ffmpeg.exe` and `ffprobe.exe` in `C:\Tools\yt-dlp\`

## Build

Open `YoutubeMp3Downloader.slnx` in Visual Studio with .NET 10 and WPF support, or run:

```powershell
dotnet build -c Release
```

## Usage

Paste a YouTube URL or video ID and click **Download MP3**. Files are saved to your user's Downloads folder.

The app also accepts YouTube URLs through the registered `youtube-downloader-pv:` protocol. The Tampermonkey userscript is in `userscripts/`.

On startup, the app checks the yt-dlp version date (3-month threshold) and the FFmpeg executable's last-modified date (6-month threshold). Outdated tools trigger update notices; updates are manual.

## Tool locations

- yt-dlp: https://github.com/yt-dlp/yt-dlp/releases/latest
- FFmpeg: https://github.com/BtbN/FFmpeg-Builds/releases/latest

Replace the executables in `C:\Tools\yt-dlp\`.

Use this app only for content you are authorized to download.
