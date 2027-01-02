# MediaArchivist

**Latest Windows beta: v0.3.6-beta.2 · experimental pre-release · MIT-licensed original code**

[Download the latest Windows x64 portable beta](https://github.com/giveme30colouring-ship-it/MediaArchivist/releases/download/v0.3.6-beta.2/Media-Archivist-0.3.6-beta.2-windows-x64-portable.zip) · [Release notes and SHA-256](https://github.com/giveme30colouring-ship-it/MediaArchivist/releases/tag/v0.3.6-beta.2)

[Official download and platform guide](https://mediaarchivist-beta.inspiringdeer8.chatgpt.site/) · [Archivist Labs app directory](https://archivistlabs.co.uk/) · [Support by email](mailto:support@archivistlabs.co.uk)

The portable beta is unsigned and self-contained (.NET 10). It is not an installer, Store release or production-ready build.

## Beta editions

- **Windows x64:** [v0.3.6-beta.2 optimized portable pre-release](https://github.com/giveme30colouring-ship-it/MediaArchivist/releases/tag/v0.3.6-beta.2) includes the refreshed original mascot, optional animation and more efficient navigation. [Exact optimized source](../../tree/windows-v0.3.6-beta.2-optimized). [v0.3.5](../../releases/tag/v0.3.5) is the older unsigned installer, not the latest beta. Signing, installation/upgrade and real-provider verification for the new portable edition remain incomplete.
- **Linux:** [0.3.6-beta.1 experimental local, read-only edition](../../tree/linux-v0.3.6-beta.1), with [tested package and checksums](https://mediaarchivist-beta.inspiringdeer8.chatgpt.site). Requires ASP.NET Core 10; localhost and disposable providers only. This is a separate limited beta, not feature parity with Windows.
- **Chrome:** [0.1.0 experimental developer source beta](../../tree/chrome-v0.1.0-developer-beta). Offline tests passed; actual Chrome installation and popup testing remain unverified. No Chrome Web Store listing.
- **iPhone and Android:** companion editions in development; native mobile releases are not yet available.

The Linux source branch is not a stable Windows update or a GitHub release tag. Follow its own instructions and limitations.

[MIT License](LICENSE) · [Licensing scope](LICENSING.md) · [Third-party notices](THIRD-PARTY-NOTICES.md)

MediaArchivist is the new name for the existing Jellyfin companion project. The rebrand retains the Archivist mascot and underlying configuration format. The v0.3.5 installer includes a startup-shortcut migration correction and passed clean-install and v0.3.3 upgrade verification on Windows 10 x64.

**Windows desktop + responsive browser dashboard.** Help shape the project: [volunteer for beta testing](../../issues/new/choose), report bugs or suggest features. AI-assisted development; independent and community-driven.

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

[Mobile preview](docs/mobile-torrents.jpg) · [Short screenshot demonstration (WebM)](docs/demo.webm) · [Watch the public YouTube showcase](https://youtu.be/KfiLwi8L2Ok)

## Installation

**Newest portable beta:** download [v0.3.6-beta.2](https://github.com/giveme30colouring-ship-it/MediaArchivist/releases/tag/v0.3.6-beta.2), verify the ZIP SHA-256 `70D38C85E679BD1D96DCB79BC0C6787C1DCDDD95D5393CF30AC07BB6779984D5`, extract the entire folder and run `MediaArchivist.exe` first in a disposable Windows account or VM. Back up your settings/data and stop existing instances before replacing an installation. No automatic beta update; do not disable security protections.

**Older installer:** Download [MediaArchivist v0.3.5](../../releases/tag/v0.3.5), an unsigned, self-contained Windows x64 installer. Verify its SHA-256 before running it: `ccb00daa36b7bed48bd2cc6da26f61d6d2f87f430704a1a0eb98c0f71194b82b`. Do not disable Windows security protections. Use a disposable test environment first. Install as the Windows user who will run the dashboard. On first launch the Archivist guide explains setup. Open Settings, enter your Jellyfin URL and API key, load profiles, select yours, and save. Optional Sonarr/Radarr, TMDB and torrent client configuration can be added later. The connection-test button checks values without saving them.

Browser access is optional. Set a unique administrator password and optionally a different read-only password. Bind to localhost or a private LAN IP assigned to the computer. Use a trusted private LAN/VPN; HTTP is not independently encrypted. Do not forward the port to the public internet. A trusted HTTPS reverse proxy may be configured using the optional HTTPS origin setting.

## Build and tests

The main branch contains the earlier .NET 8 source. For the current .NET 10 portable beta, follow the instructions in the [optimized developer branch](../../tree/windows-v0.3.6-beta.2-optimized).

Older main branch: Windows x64, .NET 8 SDK and Inno Setup 6:

```powershell
powershell -File .\build.ps1
node browser-selftest.cjs .\publish\MediaArchivist.exe
```

The integration test requires a recent Node runtime with WebSocket support and Microsoft Edge. It uses a synthetic library, isolated credentials, loopback and temporary browser profiles. The current test suite covers administrator and read-only login, unauthorized requests, CSRF, library controls, discovery, requests, simulated direct adds, monitoring, 19 responsive pages and Watch Later. It does not modify a real library.

## Troubleshooting

- Connection failed: verify the service URL, key, network and selected Jellyfin profile using Test connections and Server Health.
- Discover empty: verify the TMDB read access token and duplicate-checking services. Existing/unverified titles may be hidden.
- Browser unavailable: verify the selected private IP, port, password and LAN/VPN firewall scope. Do not use public port forwarding.
- Read-only sign-in: browsing is allowed; all API POST changes and manual server refreshes are rejected. Use administrator access for management.
- Missing metadata: details and artwork depend on provider data.
- Update checks: this build was designed for a private repository. Public update behaviour has not yet been validated; use the release page rather than providing a GitHub token.

## Release status

This is an experimental public preview, not a production-ready release. The newest Windows portable beta passed 637/637 extracted payload checks, 44 browser groups and 9 HTTP security checks. The seven-day stability run is ongoing on an earlier separate candidate; it does not certify this optimized package. Physical mobile testing, signing, installer/upgrade testing for the optimized edition and real-provider interoperability remain incomplete. The following history refers to the earlier releases. The previous v0.3.3 build passed clean Windows 10 x64 installation, uninstall and reinstall. The v0.3.4 rebrand passed all 18 native navigation pages and the synthetic browser integration suite (19 pages at four viewport widths). A Windows 10 upgrade preserved the executable, uninstall identity and all four existing data files; the startup shortcut did not migrate. The exact published v0.3.5 installer passed fresh installation on ComTEST2 and upgrade on ComTEST, preserving the four existing data files and startup preference; both installations launched successfully and rejected unauthenticated API requests. The local v0.3.5 synthetic browser suite also passed. Actual provider setup, upgrades from releases older than v0.3.3, physical mobile/HTTPS testing, the seven-day stability test, independent security and redistribution/licensing review remain incomplete. Windows 11 compatibility has not been verified on a clean machine. See [release readiness](RELEASE-CHECKLIST.md), [security notes](SECURITY.md) and [feedback guide](FEEDBACK.md). The original application code and documentation are now MIT-licensed. Third-party components, service marks and artwork remain subject to separate rights; the full bundled installer is not yet cleared for unrestricted redistribution. See [licensing scope](LICENSING.md). Please do not post credentials, private library information or vulnerability details in public issues.

## Credits

Independent project; not affiliated with Jellyfin, Sonarr, Radarr, IMDb, TVmaze or TMDB. TV data: TVmaze (CC BY-SA). This product uses the TMDB API but is not endorsed or certified by TMDB. Service icons sourced from https://github.com/homarr-labs/dashboard-icons; respective marks belong to their owners. Original Archivist artwork retained. Third-party licence and trademark review remains outstanding for unrestricted redistribution of the bundled installer.
