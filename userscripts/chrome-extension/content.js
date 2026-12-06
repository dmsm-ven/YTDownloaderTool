(() => {
    "use strict";

    const BUTTON_ID = "yt-downloader-chrome-button";
    const MICROPHONE_SELECTOR = "#voice-search-button";

    function isWatchPage() {
        const url = new URL(window.location.href);
        return url.hostname === "www.youtube.com"
            && url.pathname === "/watch"
            && Boolean(url.searchParams.get("v"));
    }

    function createButton() {
        const button = document.createElement("button");
        button.id = BUTTON_ID;
        button.type = "button";
        button.title = "Open in YouTube MP3 Downloader";
        button.setAttribute("aria-label", "Open in YouTube MP3 Downloader");

        // Build the SVG with DOM methods to avoid Trusted Types / innerHTML issues.
        const svgNs = "http://www.w3.org/2000/svg";
        const svg = document.createElementNS(svgNs, "svg");
        svg.setAttribute("viewBox", "0 0 24 24");
        svg.setAttribute("width", "21");
        svg.setAttribute("height", "21");
        svg.setAttribute("fill", "none");
        svg.setAttribute("stroke", "currentColor");
        svg.setAttribute("stroke-width", "2");
        svg.setAttribute("stroke-linecap", "round");
        svg.setAttribute("stroke-linejoin", "round");
        svg.setAttribute("aria-hidden", "true");

        const path = document.createElementNS(svgNs, "path");
        path.setAttribute("d", "M12 3v12m0 0 4-4m-4 4-4-4M5 17v3h14v-3");
        svg.appendChild(path);
        button.appendChild(svg);

        button.addEventListener("click", () => {
            if (!isWatchPage()) {
                return;
            }

            const targetUrl = window.location.href;
            const protocolUrl = "youtube-downloader-pv:" + encodeURIComponent(targetUrl);
            window.location.href = protocolUrl;
        });

        return button;
    }

    function removeButton() {
        document.getElementById(BUTTON_ID)?.remove();
    }

    function ensureButton() {
        if (!isWatchPage()) {
            removeButton();
            return;
        }

        if (document.getElementById(BUTTON_ID)) {
            return;
        }

        const microphone = document.querySelector(MICROPHONE_SELECTOR);
        if (!microphone || !microphone.parentElement) {
            return;
        }

        microphone.insertAdjacentElement("afterend", createButton());
    }

    // YouTube is a single-page application. Re-check after internal navigation.
    document.addEventListener("yt-navigate-finish", ensureButton);
    document.addEventListener("yt-page-data-updated", ensureButton);
    window.addEventListener("popstate", ensureButton);

    // YouTube may recreate the toolbar dynamically.
    const observer = new MutationObserver(() => {
        if (isWatchPage() && !document.getElementById(BUTTON_ID)) {
            ensureButton();
        } else if (!isWatchPage()) {
            removeButton();
        }
    });

    observer.observe(document.documentElement, {
        childList: true,
        subtree: true
    });

    ensureButton();
})();
