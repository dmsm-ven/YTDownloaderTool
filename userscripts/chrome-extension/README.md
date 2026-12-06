# YouTube MP3 Downloader — Chrome extension

Personal Chrome extension (Manifest V3). It adds a 40×40 black download button next to YouTube's microphone button on `youtube.com/watch` pages.

Clicking the button passes the current watch URL to the Windows protocol handler:

`youtube-downloader-pv:`

The WPF application must have registered this protocol in Windows (the existing `ProtocolRegistrationService` in YTDownloaderTool does that).

## Install in Google Chrome

Chrome does not install an extension directly from a ZIP archive. Extract the ZIP first:

1. Extract the archive to a permanent folder.
2. Open `chrome://extensions`.
3. Enable **Developer mode**.
4. Click **Load unpacked**.
5. Select this folder (the one containing `manifest.json`).
6. Open or refresh a YouTube watch page.

Do not delete or move the extracted folder after installing. Chrome loads the extension from that location.

## Notes

- No store account or publication is required.
- The extension requests no special Chrome permissions.
- It runs only on `https://www.youtube.com/watch*`.
- YouTube is a single-page application, so the script handles internal navigation and dynamically recreated toolbar elements.
- The Tampermonkey userscript can remain installed. If both are active, they may both add their own buttons.

## Files

- `manifest.json` — Manifest V3 configuration.
- `content.js` — creates the button and hands off the current URL.
- `styles.css` — 40×40 black circular button styling.
