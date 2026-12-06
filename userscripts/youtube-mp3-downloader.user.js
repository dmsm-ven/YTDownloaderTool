// ==UserScript==
// @name         YouTube MP3 Downloader
// @namespace    https://github.com/dmsm-ven/YTDownloaderTool
// @version      1.1.2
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
    const CHECK_INTERVAL_MS = 3000;

    let checkCount = 0;

    function createDownloadButton() {
        const voiceButtonContainer = document.querySelector('#voice-search-button');
        if (!voiceButtonContainer || document.getElementById(BUTTON_ID)) {
            return false;
        }

        // Clone YouTube's microphone control to inherit its current styling.
        const downloadContainer = voiceButtonContainer.cloneNode(true);
        downloadContainer.id = BUTTON_ID;

        const button = downloadContainer.querySelector('button');
        if (!button) {
            console.log('[YouTube MP3 Downloader] Microphone container found, but its button element is not available yet.');
            return false;
        }

        button.setAttribute('aria-label', 'Download audio with YouTube MP3 Downloader');
        button.setAttribute('title', 'Download audio');
        button.removeAttribute('aria-pressed');

        // Replace the microphone SVG with a download icon.
        const svgHost = button.querySelector('svg');
        if (svgHost) {
            const downloadPath = document.createElementNS('http://www.w3.org/2000/svg', 'path');
            downloadPath.setAttribute('d', 'M5 20h14v-2H5v2zM19 9h-4V3H9v6H5l7 7 7-7z');
            svgHost.replaceChildren(downloadPath);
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

            // Encoding the complete URL preserves &, ?, and other URL characters.
            window.location.href = PROTOCOL + encodeURIComponent(currentUrl);
        });

        voiceButtonContainer.insertAdjacentElement('afterend', downloadContainer);
        console.log('[YouTube MP3 Downloader] Download button added next to the microphone button.');
        return true;
    }

    function checkForMicrophoneButton() {
        checkCount++;
        console.log('[YouTube MP3 Downloader] Check #' + checkCount + ': looking for the microphone button...');

        if (document.getElementById(BUTTON_ID)) {
            console.log('[YouTube MP3 Downloader] Download button is already present. Stopping checks.');
            return;
        }

        if (createDownloadButton()) {
            console.log('[YouTube MP3 Downloader] Microphone button found after ' + checkCount + ' check(s). Stopping checks.');
            return;
        }

        console.log('[YouTube MP3 Downloader] Microphone button not found. Retrying in ' + (CHECK_INTERVAL_MS / 1000) + ' seconds.');
        window.setTimeout(checkForMicrophoneButton, CHECK_INTERVAL_MS);
    }

    // Wait three seconds after page load before the first check.
    console.log('[YouTube MP3 Downloader] Script loaded. First microphone-button check in 3 seconds.');
    window.setTimeout(checkForMicrophoneButton, CHECK_INTERVAL_MS);
})();
