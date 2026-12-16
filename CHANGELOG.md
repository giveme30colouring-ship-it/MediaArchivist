## Unreleased — public update checks
- Make manual update checks available without a GitHub account or token. Automatic checks require explicit opt-in, run independently of library refresh, and ignore draft releases.
- Use public installer URLs, validate release metadata and SHA-256, retain explicit download and execution approval, and show read-only update status in the browser. Existing encrypted update tokens are never sent and can be removed by saving preferences.
- Add isolated updater-policy and browser-status regression checks. Windows integration and public download/upgrade verification are still required; the published v0.3.5 installer is unchanged.

## Licensing — 11 December 2026
- Original MediaArchivist application code, build/test scripts and documentation are now MIT-licensed with owner approval. Separate third-party and artwork rights are documented in LICENSING.md. Existing v0.3.5 binary is unchanged; future builds include the licence and notices.

## v0.3.5 — installer migration correction
- Preserve an existing after-sign-in startup shortcut across installer upgrades, including silent installations; create the renamed shortcut and remove the old one. Startup remains opt-in for new installations; disable it from the application settings if desired.
- v0.3.4 remains an unpublished candidate; executable and four existing data files migrated successfully on ComTEST, but its startup shortcut migration failed. The exact v0.3.5 GitHub installer passed Windows 10 clean installation, v0.3.3 upgrade, data and startup preservation, launch and unauthenticated API rejection. Published as an experimental prerelease.

## v0.3.4 — MediaArchivist
- Rebrand desktop, browser, installer, application identity, repository and synthetic promotional previews.
- Preserve legacy configuration storage, device identity, browser preferences and installer upgrade identity for compatibility. Installer migration requires verification before public release.
- Rebranded desktop and browser integration checks passed using isolated synthetic data.

## v0.3.3
- Native desktop button styles, wrapping card actions, library view picker, contextual toolbar, explicit details buttons, optional notifications and close-to-tray.
- Shared stability report with version-specific observed time, resource peaks, restart/gap counts and export on desktop.
- Nonce-based script CSP, strict Origin checks, session replacement and multi-tab CSRF fix.
- 27 browser checks passed; all 18 native navigation pages exercised using isolated data. NuGet package vulnerability scan reported none from configured sources.

## v0.3.2
- Cinema backdrops, clickable cast portraits and similar titles in desktop/browser details, via scoped authenticated artwork routes.
- Interactive first-run setup, optional foreground browser notifications, redirect protection and five-minute stability sampling.
- Expanded isolated browser tests passed 26 core checks. Synthetic screenshots and WebM slideshow generated.
- Release readiness, service architecture and preliminary third-party notices documented; public distribution remains gated.

## v0.3.1
- Separate administrator and optional read-only browser passwords; all API writes rejected for reader sessions, settings changes revoke sessions.
- Expanded isolated Edge tests (25 checks passed).
## v0.3.0
- Profile-scoped shared Watch Later, desktop/browser list views, first-run Archivist setup guide, connection testing, tray hide and atomic saves.
- Home-screen manifest and app icons; actual device installation requires verification.
## v0.2.5
- Consistent responsive browser controls, richer media and Discover details, clickable posters and extended viewport tests.
## v0.2.4.1
- Collapsible browser navigation, automatic initial Discover browse and progressive results.

## v0.2.4
- Browser parity: library date filters and sorting, watched/favourite actions, title dialogs, upcoming artwork, calendar day paging, active downloads, actual library and health refresh, storage forecasts and 14-day additions chart.
- Browser-specific appearance preferences, About and Updates pages; responsive navigation and focus styling.
- Optional direct browser media additions (off by default), session-bound expiring confirmations, profile/root selection, fresh duplicate checks and shared desktop/browser add gate.
- Expanded isolated Edge tests: 16 checks passed at desktop and mobile viewport widths; actual library writes were not exercised.

## v0.2.3
- Browser action centre, monitoring history and transfer speed graphs.
- qBittorrent observed counter deltas, with resets and observation gaps excluded; speed estimates when counters are unavailable.
- Authenticated remote torrent refresh with a 30-second manual cooldown.
- Browser pending request cancellation, suggestion dismissal/restore and Discover filters/sorting.
- Desktop and browser activity category filters, search and paging; browser refreshes avoid active input.
- Expanded isolated Edge integration suite passed twelve checks.

## v0.2.2
- Overview action centre; Discover sorting, dismissed suggestions and verified-only filtering.
- Authenticated browser Discover posters, bounded shared external poster cache and concurrent request deduplication.
- Stream Arr inventory entries, debounce search and avoid redundant dashboard snapshots on purely local renders.
- Paginate media requests, remove fulfilled requests after confirmed additions, track health transitions and reset stalled timers after monitoring gaps.
- Isolated signed-in Edge tests passed; live library duplicate checks completed.

## v0.2.1.1
- Include private repository prereleases in optional automatic update checks, with read-only token storage via DPAPI.
- Verify installer size and SHA-256 against GitHub release metadata; require explicit approval before running unsigned installers.
- Add short, optional Archivist pose transitions and reduced-motion handling.
- Add isolated Edge browser integration test: login, pagination, torrent monitoring, Discover review requests, mascot rendering and CSRF rejection.
- Improve compact media card layout.

## v0.2.0
- Expanded Discover recommendations, year/genre/rating filtering, additional batches and duplicate checking.
- Browser torrent monitoring, Discover and desktop-reviewed requests; mobile pagination.
- Bounded service/transfer history, storage forecasts and stalled download notifications.
- Overview, compact and accent preferences; same-account configuration backup and restore.
- Stream service JSON parsing.

## v0.1.11.1
- Shared page controls, per-section page size and five contextual Archivist poses; original approved artwork.
## v0.1.10
- Multiple torrent clients; qBittorrent 5.2+ authentication compatibility, read-only Transmission and Deluge adapters, filters and paging.
## v0.1.9
- TMDB Discover, Sonarr/Radarr add confirmation, provider-ID duplicate checks and upcoming-title details.
## v0.1.8.1–v0.1.8.4
- Compressed browser snapshots, streamed local index, watched/ignored filters, maximized window, reduced polling and revised health logo placement.

## v0.1.8
- Centered cards and headings, improved overview and mobile layout.
- Group episodes in mixed recent additions and TV Shows, retain actual episode statistics.
- Shared storage grouped by server host, path and reported capacity, with service identification logos.
- Browser artwork, persistent size-bounded poster cache and lower memory-cache limit.
- Queue progress and average observed download speed.
- Optional Windows sign-in startup and duplicate-instance guard.
- Diagnostic summary export and bounded log.

## v0.1.7.1
- Async browser lifecycle and no unnecessary restart on password changes.
- Clear settings save result and same-site login form token for mobile browser compatibility.

## v0.1.7
- Grouped icon-based sidebar, stronger footer and graphical service indicators.
- Opt-in private LAN/VPN browser access with password, restricted IP binding, and optional HTTPS reverse proxy.
## v0.1.6.1
- Ordinal calendar dates, centered color-coded release counts and day popups.
- Jellyfin unwatched count and periodic watched-state synchronization.
- Upcoming monitored missing media only in Coming Soon.
- Consistent download queue counters and paginated Sonarr/Radarr queues.
- Server health cards and disk usage bars.
- Configurable automatic refresh and fewer unnecessary redraws.
- Normal taskbar minimizing, window preferences, tray shortcuts and About.
- The Archivist application icon, branding and status messages.

## v0.1.6
- Series grouping and episode browsing.
- Library analytics, active session counts, disk space, continue watching and persistent notification history.
- Background web snapshot serialization.
- Manual private GitHub release link.
# Changelog

## 0.1.5.3
Persistent library indexing, removal of 2,000-item cap, paged browsing, redesigned calendar.
## 0.1.5.2
Independent quality scan, progress and bounded poster requests.
## 0.1.5.1
Clickable overview counters and movie/episode breakdown.
## 0.1.5
Local browser dashboard, authentication, release calendar and discovery.
## 0.1.4
Watched poster styling and film/series detail views.
## 0.1.3
Persistent quality upgrade detection.
## 0.1.2
Jellyfin favourites, watched state, release dates and compact actions.
## 0.1.1
Jellyfin authorization compatibility and version display.
## 0.1.0
Initial Windows dashboard.
