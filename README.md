# New Shit for Jellyfin

**v0.3.3 — private development alpha**

One Windows dashboard for your Jellyfin library, Sonarr, Radarr and torrent clients, with a responsive private browser interface and the Archivist mascot.

## Features

- Library browsing, series grouping, watched/unwatched filters, favourites, Watch Later, quality history, calendar and upcoming media.
- TMDB Discover with recommendation seeds, genres, rating/year filters and verified duplicate checks.
- Read-only qBittorrent, Transmission and Deluge monitoring, transfer history, storage forecasts and service availability samples.
- Browser interface with 19 pages, cinema backdrops, cast photos/profile links, similar titles, rich details, requests, optional direct additions with confirmation, separate administrator and read-only passwords.
- Poster, compact and list views, per-page preferences, interactive first-run Archivist configuration and connection tests.
- Same-account encrypted configuration backup, optional close-to-tray and privacy-preserving desktop notifications, after-sign-in startup, shared stability summaries, opt-in private GitHub update checks.
- Home-screen manifest and icons; installability depends on browser and secure origin. No offline caching of private media. Optional foreground browser notifications require a supported secure browser and permission.

## Preview (synthetic data)

![Overview](docs/overview.jpg)

![Media details](docs/media-details.jpg)

[Mobile preview](docs/mobile-torrents.jpg) · [Short screenshot demonstration (WebM)](docs/demo.webm)

## Installation

Download the Windows x64 installer from the private [releases](../../releases) page. Install as the Windows user who will run the dashboard. On first launch the Archivist guide explains setup. Open Settings, enter your Jellyfin URL and API key, load profiles, select yours, and save. Optional Sonarr/Radarr, TMDB and torrent client configuration can be added later. The connection-test button checks values without saving them.

Browser access is optional. Set a unique administrator password and optionally a different read-only password. Bind to localhost or a private LAN IP assigned to the computer. Use a trusted private LAN/VPN; HTTP is not independently encrypted. Do not forward the port to the public internet. A trusted HTTPS reverse proxy may be configured using the optional HTTPS origin setting.

## Build and tests

Windows x64, .NET 8 SDK and Inno Setup 6:

```powershell
powershell -File .\build.ps1
node browser-selftest.cjs .\publish\NewShit.exe
```

The integration test requires a recent Node runtime with WebSocket support and Microsoft Edge. It uses a synthetic library, isolated credentials, loopback and temporary browser profiles. The current test suite covers administrator and read-only login, unauthorized requests, CSRF, library controls, discovery, requests, simulated direct adds, monitoring, 19 responsive pages and Watch Later. It does not modify a real library.

## Troubleshooting

- Connection failed: verify the service URL, key, network and selected Jellyfin profile using Test connections and Server Health.
- Discover empty: verify the TMDB read access token and duplicate-checking services. Existing/unverified titles may be hidden.
- Browser unavailable: verify the selected private IP, port, password and LAN/VPN firewall scope. Do not use public port forwarding.
- Read-only sign-in: browsing is allowed; all API POST changes and manual server refreshes are rejected. Use administrator access for management.
- Missing metadata: details and artwork depend on provider data.
- Update checks: private repository requires a fine-grained Contents: read token. Installer SHA-256 is verified; unsigned installation requires approval.

## Release status

This remains a private alpha. See [release readiness](RELEASE-CHECKLIST.md) and [security notes](SECURITY.md). Pre-sign-in service hosting, signed installers, actual Safari/Android install testing and extended stability testing are not complete. Do not market this build as a production-ready public release.

## Credits

Independent project; not affiliated with Jellyfin, Sonarr, Radarr, IMDb, TVmaze or TMDB. TV data: TVmaze (CC BY-SA). This product uses the TMDB API but is not endorsed or certified by TMDB. Service icons sourced from https://github.com/homarr-labs/dashboard-icons; respective marks belong to their owners. Original Archivist artwork retained. Third-party licence and trademark review is required before public distribution.
