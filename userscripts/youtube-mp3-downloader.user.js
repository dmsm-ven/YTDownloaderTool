// ==UserScript==
// @name         YouTube MP3 Downloader
// @namespace    https://github.com/dmsm-ven/YTDownloaderTool
// @version      1.0.0
// @description  Adds a download button next to YouTube voice search and opens the desktop downloader.
// @match        https://www.youtube.com/watch*
// @match        https://youtube.com/watch*
// @run-at       document-idle
// @grant        none
// ==/UserScript==

(() => {
    'use strict';

    const BUTTON_ID = 'youtube-mp3-downloader-button';
    const PROTOCOL = 'youtube-downloader-pv:';

    function createDownloadButton() {
        const voiceButtonContainer = document.querySelector('#voice-search-button');
        if (!voiceButtonContainer || document.getElementById(BUTTON_ID)) {
            return;
        }

        // Clone YouTube's own microphone control to inherit the exact current button styling.
        const downloadContainer = voiceButtonContainer.cloneNode(true);
        downloadContainer.id = BUTTON_ID;

        const button = downloadContainer.querySelector('button');
        if (!button) {
            return;
        }

        button.setAttribute('aria-label', 'Download audio with YouTube MP3 Downloader');
        button.setAttribute('title', 'Download audio');
        button.removeAttribute('aria-pressed');

        // Replace the microphone SVG with a download-arrow SVG.
        const svgHost = button.querySelector('svg');
        if (svgHost) {
            svgHost.innerHTML = '<path d="M5 20h14v-2H5v2zM19 9h-4V3H9v6H5l7 7 7-7z"></path>';
        }

        const tooltip = downloadContainer.querySelector('tp-yt-paper-tooltip #tooltip');
        if (tooltip) {
            tooltip.textContent = 'Download audio';
        }
        const tooltipHost = downloadContainer.querySelector('tp-yt-paper-tooltip');
        if (tooltipHost) {
            tooltipHost.setAttribute('aria-label', 'Download audio');
        }

        button.addEventListener('click', (event) => {
            event.preventDefault();
            event.stopPropagation();

            const currentUrl = window.location.href;
            if (!/^https?:\/\/(www\.)?youtube\.com\/watch\?/.test(currentUrl)) {
                return;
            }

            // Encoding the complete URL keeps &, ?, and other URL characters intact.
            window.location.href = PROTOCOL + encodeURIComponent(currentUrl);
        });

        voiceButtonContainer.insertAdjacentElement('afterend', downloadContainer);
    }

    // YouTube is a SPA: the masthead and watch URL can change without a full page reload.
    const observer = new MutationObserver(() => createDownloadButton());
    observer.observe(document.documentElement, { childList: true, subtree: true });

    createDownloadButton();
})();
