# MediaArchivist public release readiness — v0.3.5

## Implemented / verified in development
- ComTEST v0.3.3 → v0.3.4: installer completed; old executable removed, all four existing data files unchanged, one renamed uninstall entry. Startup shortcut was lost; v0.3.5 corrected the issue. The exact GitHub release asset passed upgrade on ComTEST (four data files preserved, startup migrated) and fresh install on ComTEST2 (startup off by default). Both launched successfully and rejected unauthenticated API requests. The local v0.3.5 browser integration suite passed.
- v0.3.4 rebrand: all 18 native navigation pages and the isolated 19-page browser integration suite passed; regenerated three synthetic screenshots and a WebM demonstration. Installer upgrade, startup migration and clean installation need verification.
- Native desktop (all 18 navigation pages exercised) and 19-page responsive browser dashboard; isolated Edge integration suite passed 27 core checks, including administrator/read-only authorization, CSRF, media controls and cinema artwork.
- First-run interactive configuration for new installations, connection tests, Watch Later, list/compact/poster views, tray hide.
- Backdrops, actor images/profile links, similar titles and richer provider details.
- Optional notifications while the page is open; secure-context and browser permission dependent.
- Home-screen manifest and icons. No offline private library cache.
- Version-specific stability report and sample logging started: five-minute process and connection samples with 14-day retention.
- Sanitized screenshots and short WebM screenshot slideshow; private source and release documentation backed up.
- Previous v0.3.2 installer upgrade passed; v0.3.3 binary installed and release build pending. NuGet package audit reported no vulnerable packages from configured sources. Fresh-machine and independent security tests remain required.

## Release gates remaining
- Complete UI-independent service architecture and secure pre-sign-in migration; see SERVICE-DESIGN.md.
- Seven full days of observations for a single candidate build, including downtime/restarts, resource growth, network failures and recovery. Sample counts alone do not prove continuous uptime.
- Additional upgrade, uninstall and rollback testing on other supported Windows versions; Windows 10 x64 clean install and v0.3.3 upgrade passed.
- Full independent security review, dependency audit and HTTPS reverse proxy verification; actual iOS Safari/Android tests and home-screen installation.
- Background push notifications (foreground browser alerts implemented only).
- Obtain a trusted code-signing certificate and sign/timestamp installers; verify upgrade signature policy. SHA-256 verification alone is not code signing.
- Live provider artwork/metadata verification, real add/mutation tests against a disposable library, Transmission and Deluge compatibility.
- Final redistribution rights and notices review for artwork, marks, dependencies and installer. Owner approved MIT licensing for original code on 11 December 2026; see LICENSE, LICENSING.md and THIRD-PARTY-NOTICES.md.
- Public repository and issue tracker are live; adapt public release update flow.

The repository is public as an experimental preview. v0.3.5 is a published experimental prerelease, not a production-ready version. Keep future release candidates in draft until installation and migration tests have passed; production readiness remains gated.
