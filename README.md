# Media Archivist Chrome Companion 0.1.0 — developer source beta

**Experimental developer preview. Source only. Not published in the Chrome
Web Store and not verified as an installable Chrome release.** This is a
lightweight Manifest V3 toolbar companion for an existing Media Archivist
server, not a media server, a Jellyfin client, or a standalone mobile app.

## What it does

- Explicitly saves your chosen Media Archivist **server root** in Chrome
  extension local storage. It does not sync the value to your account.
- Opens Dashboard or Calendar in a new tab only when you click a button.
  The browser connects to that address normally. The extension does not
  make background requests, poll, check server availability, read tabs
  or cookies, access API keys or passwords, inject code into websites
  or automatically navigate.
- Accepts HTTPS roots and, only after explicit acknowledgment, unencrypted
  HTTP on literal private addresses/localhost. It rejects credentials,
  paths, parameters/fragments, public plain HTTP and ambiguous IPs.
  You are responsible for choosing your own trusted Media Archivist server.
- Manifest V3, only the `storage` permission. Zero host permissions,
  zero optional host permissions, no background service worker, content
  scripts, web-accessible resources, remote code or network-capable
  extension-page CSP. No telemetry. Normal website authentication applies.

## Offline developer verification

Unzip into a new folder. Verify the SHA256SUMS.txt manifest
(`sha256sum -c SHA256SUMS.txt` on Linux) and run:

```sh
node --test tests/*.test.mjs
```

61/61 Node tests pass (54 prior behavior and 7 branding checks), including mocked Chrome popup, storage and tab
workflows, rejected URL inputs, no host permissions and static manifest
and local icon checks. The original validation/navigation/storage logic
are byte-for-byte unchanged from private QA ZIP SHA-256
7764417d76789170927d5a78ec08f4590c704cb128c2263750ecb30484e69a66.
The original approved public logo and six mascot artworks are restored. The extension icons are exact embedded native-size PNG frames of the original ICO. The original default mascot is visible in the popup. The separately approved original assets remain outside MIT as described in ARTWORK-PERMISSION.md. The prior geometric icon generator is not part of this branch. The original frames are reproducible using node extract-original-icons.mjs.

Actual browser verification is **outstanding**. In two authorized
isolated smoke attempt, official Chrome for Testing 159.0.8154.112 on
Windows 10 started, but Windows sandbox access denial 0x5 prevented
a child process from launching; the extension was never loaded. No
sandbox/security change was made. There is no verified browser installation,
actual extension popup render, actual server navigation, Chrome Store submission or physical
mobile test. A real Chromium static popup render with mocked extension API at widths 320, 360 and 390 px confirmed the spaced title fits and both original images are loaded, with no horizontal overflow. This is not an installed extension test. No live provider was contacted. Test in a disposable developer
profile only, not your primary browser; keep all browser security protections
enabled and stop if installation is blocked or warnings are unexpected.

For developers who choose to perform the outstanding actual-browser test,
Google documents loading unpacked development extensions here:
https://developer.chrome.com/docs/extensions/get-started/tutorial/hello-world .
The source directory to test is `extension/`. This is not a recommendation
for ordinary users to install an unverified extension.

## Server compatibility notes

The quick-link targets were confirmed in the v0.3.5 Windows dashboard
source (root and `/#calendar`). Example **fictional** server roots:
`https://media.example.local` or `http://192.168.1.33:8097`.
Use your own private Media Archivist dashboard's exact root address, not
the Jellyfin/Sonarr/Radarr endpoint; do not enter a credential or token.
Calendar uses a Windows dashboard route and may require selecting Calendar
after sign-in. The separate Linux read-only beta does **not** implement
that calendar route, so only its Dashboard link is suitable. No future
server compatibility is assumed.

Use a trusted private LAN or correctly configured private HTTPS origin.
HTTP is unencrypted. Never expose Media Archivist HTTP to the internet,
forward ports or disable security settings. The address can be forgotten
without changing the server, normal browser website login or media data.

## License and attribution

Original Media Archivist code and original docs are MIT licensed by the
project owner (see LICENSE and UPSTREAM-LICENSING.md). This developer source beta includes only the separately approved original Media Archivist logo and six original mascot artworks (see ARTWORK-PERMISSION.md). No private/custom character, service logos, third-party promotional art, user settings or runtime is included. The Media Archivist project is independent of Chrome, Jellyfin, Sonarr and Radarr. No third-party marks or artwork are relicensed.
