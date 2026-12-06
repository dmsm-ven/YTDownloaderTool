// ==UserScript==
// @name         YouTube MP3 Downloader
// @namespace    https://github.com/dmsm-ven/YTDownloaderTool
// @version      1.2.0
// @description  Adds a standalone download button next to YouTube voice search and opens the desktop downloader.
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

        // Build a standalone control instead of cloning YouTube's microphone button.
        // This prevents inherited YouTube styles from collapsing or hiding the button.
        const downloadContainer = document.createElement('div');
        downloadContainer.id = BUTTON_ID;
        downloadContainer.setAttribute('style',
            'display:inline-flex !important;' +
            'align-items:center !important;' +
            'justify-content:center !important;' +
            'flex:0 0 40px !important;' +
            'width:40px !important;' +
            'min-width:40px !important;' +
            'max-width:40px !important;' +
            'height:40px !important;' +
            'min-height:40px !important;' +
            'max-height:40px !important;' +
            'margin:0 0 0 8px !important;' +
            'padding:0 !important;' +
            'box-sizing:border-box !important;'
        );

        const button = document.createElement('button');
        button.type = 'button';
        button.setAttribute('aria-label', 'Download audio with YouTube MP3 Downloader');
        button.setAttribute('title', 'Download audio');
        button.setAttribute('style',
            'display:flex !important;' +
            'align-items:center !important;' +
            'justify-content:center !important;' +
            'flex:0 0 40px !important;' +
            'width:40px !important;' +
            'min-width:40px !important;' +
            'max-width:40px !important;' +
            'height:40px !important;' +
            'min-height:40px !important;' +
            'max-height:40px !important;' +
            'margin:0 !important;' +
            'padding:0 !important;' +
            'border:0 !important;' +
            'border-radius:50% !important;' +
            'background:#0f0f0f !important;' +
            'color:#fff !important;' +
            'box-shadow:none !important;' +
            'cursor:pointer !important;' +
            'box-sizing:border-box !important;' +
            'appearance:none !important;' +
            '-webkit-appearance:none !important;'
        );

        const svg = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
        svg.setAttribute('viewBox', '0 0 24 24');
        svg.setAttribute('width', '22');
        svg.setAttribute('height', '22');
        svg.setAttribute('fill', 'currentColor');
        svg.setAttribute('aria-hidden', 'true');
        svg.style.setProperty('display', 'block', 'important');
        svg.style.setProperty('width', '22px', 'important');
        svg.style.setProperty('height', '22px', 'important');
        svg.style.setProperty('pointer-events', 'none', 'important');

        const downloadPath = document.createElementNS('http://www.w3.org/2000/svg', 'path');
        downloadPath.setAttribute('d', 'M5 20h14v-2H5v2zM19 9h-4V3H9v6H5l7 7 7-7z');
        svg.appendChild(downloadPath);
        button.appendChild(svg);
        downloadContainer.appendChild(button);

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
