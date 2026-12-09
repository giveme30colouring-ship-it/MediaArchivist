# New Shit for Jellyfin
**Version 0.1.5.3 - experimental Windows alpha**

A native Windows companion dashboard for Jellyfin, Sonarr and Radarr, with a local browser interface.

## Features
- Recent media, watched indicators, Jellyfin favourites and movie/series details.
- Daily, weekly and monthly counters; movie/episode breakdown; download queue.
- Persistent library index, paged browsing, quality-upgrade history and notifications.
- Release calendars with Sonarr/Radarr, plus TVmaze and optional TMDB discovery in the browser.
- Password-protected, read-only browser dashboard on localhost (default port 8097).

## Build
Windows x64, .NET 8 SDK, Inno Setup 6. Run from the project directory:

    powershell -File .\build.ps1

Portable output: publish\NewShit.exe.
Installer output: installer\NewShit-Setup-v0.1.5.3.exe.

## Configure
Enter your own server URLs and API keys in Settings; select your Jellyfin profile. Set a browser password of at least 12 characters, or disable browser access. Optional TMDB Read Access Token enables movie discovery. Runtime configuration and local library history live under the current user's LocalAppData\NewShit directory and must not be committed.

## Status and limitations
This version has compiled and launched on Windows, but full-library indexing, external calendar data, authentication and all API actions require further functional testing. Browser access is local-only; do not expose the HTTP listener to other machines. No Windows service yet. The first library scan can take considerable time. Installer is unsigned. Jellyfin server version compatibility is not guaranteed.

## Credits
Independent project; not affiliated with Jellyfin, Sonarr, Radarr, IMDb, TVmaze or TMDB.
TV data: TVmaze (CC BY-SA). This product uses the TMDB API but is not endorsed or certified by TMDB.

## v0.1.6.1
The Archivist mascot appears on the desktop, browser dashboard, server health and notification views. This version adds grouped series, library analytics, server health, a calendar with date popups, a unified paginated download queue and configurable refresh. The browser is still localhost-only in v0.1.6.1; secure remote access and unattended updates are not implemented. The app's status views depend on supported Jellyfin, Sonarr and Radarr API endpoints. The icon and mascot assets are included for building the installer.

## v0.1.8
The desktop and browser have centered media cards, grouped recent series, service-logo health cards, matching shared-storage grouping, browser artwork, cached posters, download progress and measured average queue speed, startup with Windows, and diagnostics. Private LAN/VPN access is opt-in and binds only to the selected private IPv4 address, with a password and restricted firewall. Do not forward the port publicly. Direct HTTP is not independently encrypted. Automatic startup runs after Windows user sign-in, not as a system service. Automatic unattended updates are not implemented.
Service identification icons sourced from https://github.com/homarr-labs/dashboard-icons (Jellyfin, Sonarr, Radarr); respective marks belong to their owners. New Shit is not affiliated with these projects.