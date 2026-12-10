# Public release readiness

## Verified in development
- [x] Native Windows dashboard, browser login and responsive navigation.
- [x] Shared Watch Later, poster/compact/list views, first-run setup guide and non-saving connection tests.
- [x] Rich media details and verified Discover duplicate checks.
- [x] Read-only browser role with server-side rejection of API writes.
- [x] Browser integration suite passed 25 checks on isolated data, including 19 pages at 320, 390, 768 and 1440 px (390 px tested for viewport overflow).
- [x] Application runs on the development PC; live Jellyfin/Sonarr/Radarr/qBittorrent refreshes observed.
- [x] Home-screen manifest and icon endpoints; no offline library cache.
- [x] Private source backup and setup/troubleshooting documentation.

## Required before public beta
- [ ] Clean install and upgrade on fresh Windows 10/11 machines, rollback and uninstall tests.
- [ ] Native non-interactive Windows service with protected credential provisioning, service/desktop coordination, restart and shutdown tests.
- [ ] Independent security review, reverse-proxy HTTPS verification, authorization abuse tests, dependency audit and secure update threat model.
- [ ] Obtain a code-signing certificate and sign/timestamp installers; verify upgrade signature policy.
- [ ] Actual Safari and Android browser tests, home-screen installation, accessibility and visual review.
- [ ] Seven-day stability soak with RAM/CPU, refresh latency, error and recovery tracking; benchmark on representative hardware.
- [ ] Real Sonarr/Radarr add and Jellyfin state mutation tests using a disposable library; Transmission and Deluge compatibility tests.
- [ ] Further visual features: cinema backdrops, cast photographs and clickable credits, similar titles; improve first-run guide into a complete guided configuration wizard.
- [ ] Notifications design, explicit consent, and delivery tests.
- [ ] Review redistribution rights, attribution and third-party licence notices; select project licence with owner approval.
- [ ] Prepare sanitized screenshots and demonstration video; verify no real URLs, account details or private titles are exposed.
- [ ] Owner approval for public repository, issue tracker and release. Adapt update checks for public releases.
