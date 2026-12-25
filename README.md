# YouTube MP3 Downloader

Windows WPF app (.NET 10) that downloads YouTube audio as MP3 using yt-dlp and FFmpeg.

## Requirements

- Windows 10/11 x64
- .NET 10 Desktop Runtime
- `yt-dlp.exe`, `ffmpeg.exe` and `ffprobe.exe` in `C:\\Tools\\yt-dlp\\`
- Deno JavaScript runtime (required by current YouTube player challenge checks)

## YouTube authentication (cookies)

YouTube may require an authenticated browser session. The app automatically uses the optional cookie file:

`C:\\Tools\\yt-dlp\\youtube-cookies.txt`

To create it:

1. Sign in to YouTube in Chrome.
2. Use a trusted local-only cookies exporter (for example, **Get cookies.txt LOCALLY**) to export YouTube cookies in Netscape format.
3. Save the exported file as `youtube-cookies.txt` in `C:\\Tools\\yt-dlp\\`.
4. Restart the app if it was already running.

The cookie file is optional. If it is absent, the app starts yt-dlp without the `--cookies` argument. Cookies are session credentials: do not share the file, upload it, or commit it to Git. The repository .gitignore explicitly excludes cookie text files.

Cookies expire and may need to be exported again if YouTube starts requiring sign-in.

## JavaScript challenge solving (Deno)

The app passes `--remote-components ejs:github` to yt-dlp for both video metadata extraction and audio downloads. yt-dlp uses the EJS challenge solver, and Deno provides the JavaScript runtime needed by current YouTube checks.

Install Deno from the official instructions: https://docs.deno.com/runtime/getting_started/installation/

After installation, open a new PowerShell window and verify that Deno is available:

```powershell
deno --version
```

Deno must be available on the PATH inherited by the app. If the app was open during installation, close and restart it.

The `ejs:github` remote component may require internet access to retrieve the challenge scripts from GitHub.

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

Replace the executables in `C:\\Tools\\yt-dlp\\`.

Use this app only for content you are authorized to download.
