# Media Archivist mobile companion — developer beta

This is a generic source-only Android/iPhone PWA companion for opening your own running Media Archivist web dashboard. It is not a hosted server, a separate media player or native iOS IPA. It does not contain any user's home server address, authentication information, media, user records or production service configuration.

## Try locally

Use any secure localhost static host serving the contents of this directory (e.g. a standard static server). The app shell itself uses only its local static files and artwork. On a mobile device a separately authorized HTTPS deployment is required to install the PWA; do not expose or port-forward your own media server simply to use this companion.

Open in Safari on iPhone/iPad and choose Share → Add to Home Screen, where available. On Android use a compatible browser's install/add-to-home-screen option. Enter a trusted server origin. The companion reviews the exact destination and opens it in a separate browser context, without saving the address.

HTTPS preferred. An explicit RFC1918 local IPv4 HTTP origin is accepted only for connected, trusted home Wi-Fi with an explicit warning. HTTP is not encrypted; avoid sensitive/reused passwords. No path, credential, query, fragment, ambiguous host or non-HTTP(S) scheme is accepted. Browser certificate and login handling are independent of this companion.

## Verification

Node test-origin.cjs and test-pwa.cjs are synthetic unit/isolated Chromium test harnesses. The browser harness uses the Chrome installation path on Windows, creates a fresh temporary synthetic profile, binds only 127.0.0.1, never follows the external/synthetic destination and tests original artwork byte hashes, mobile layout, manifest, service worker, offline shell, connection review and no browser storage. Real Android/iOS OS install and user dashboards are unverified. No release tag or updater-facing installer is produced. Artwork rights separate from MIT code (ARTWORK-NOTICE.md).
