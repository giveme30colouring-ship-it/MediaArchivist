# New Shit for Jellyfin
**v0.2.4 — experimental Windows x64 alpha**

Native Windows desktop dashboard for Jellyfin, Sonarr, Radarr and torrent clients. The Archivist mascot reflects real dashboard activity.

## Features
- Indexed library, grouped series, favourites, watched and ignored filters, per-page preferences, quality history, calendar and coming-soon releases.
- TMDB Discover with recommendations seeded from watched/favourite provider IDs, genres, rating, year and additional results; duplicate checks against Jellyfin and Sonarr/Radarr; dismissible suggestions, sorting and verified-only filtering.
- Read-only qBittorrent, Transmission and Deluge monitoring. qBittorrent has been tested against a live server; other client compatibility needs testing.
- Private, password-protected browser dashboard with torrent monitoring, remote refresh, monitoring history, Discover preferences and request cancellation. Browser requests enter a desktop review queue by default. The Windows administrator may opt in to direct browser additions; each requires explicit confirmation, profile/root selection and a fresh duplicate check.
- Overview action centre, bounded speed and availability history, observed client counter deltas where available, otherwise estimated transfer totals, storage forecasts after sufficient samples, notifications, display preferences and optional Archivist animations.
- Same-account encrypted configuration backup and restore.
- Opt-in automatic update checks every six hours for this private repository, using a user-provided GitHub fine-grained token with Contents: read. Installers are checked against release SHA-256 metadata and require explicit confirmation. No unattended installation of unsigned executables.

## Build and test
Windows x64, .NET 8 SDK and Inno Setup 6:
```powershell
powershell -File .\build.ps1
node browser-selftest.cjs .\publish\NewShit.exe
```
The browser test requires Node 24 or a compatible WebSocket runtime and Microsoft Edge. It starts an isolated loopback fixture with synthetic media, random test credentials and a temporary browser profile. It does not access production accounts. Installer: `installer\NewShit-Setup-v0.2.4.exe`.

## Configuration and security
Enter server URLs and API keys in Settings, select the Jellyfin profile, and configure TMDB if desired. Browser access is opt-in via password, localhost or an explicitly selected private LAN IPv4 address. Restrict the firewall to trusted LAN/VPN ranges. Never forward the HTTP listener to the public internet; HTTP is not independently encrypted. An HTTPS reverse proxy is optional. Secrets are encrypted for the current Windows account. Never commit runtime files, backups, API keys, tokens, library data or logs. Keep configuration backups private.

## Limitations
Windows startup currently runs after user sign-in; a separate non-interactive service and credential migration are not implemented. Installers are unsigned. GitHub automatic checks require a configured read-only token; authenticated updater download/install still needs end-to-end testing. Browser requests require desktop review unless direct additions are enabled. Server credentials, connection configuration, Windows startup, backups and installer execution remain desktop-only. Availability is sampled, not continuous uptime; transfer totals are estimates. Extended stability and non-qBittorrent client testing remain outstanding.

## Credits
Independent project; not affiliated with Jellyfin, Sonarr, Radarr, IMDb, TVmaze or TMDB. TV data: TVmaze (CC BY-SA). This product uses the TMDB API but is not endorsed or certified by TMDB. Service icons sourced from https://github.com/homarr-labs/dashboard-icons; respective marks belong to their owners.
