# Archivist v0.3.6-beta.2 — Windows x64 developer beta candidate
Private review artifact; NOT published. This candidate combines 100 numbered, tested improvements and the approved visible Archivist branding. Internal executable, assembly, application data folder, mutex, startup shortcut and GitHub repository identities remain compatible with the existing project. The public stable release remains v0.3.5 until separately approved.

Highlights:
- Safer Jellyfin/Sonarr/Radarr/TMDB request validation, bounded response and image decoding, profile-scoped data and cache results.
- More reliable backup/restore safeguards, preference and request durability, updater validation, no silent ambiguous/degraded results.
- Browser dashboard async-race protection, navigation and accessibility, discovery, activity, monitoring and torrent UX.
- Neutral geometric placeholders: no personal mascot, original service logos, credentials, user library, or third-party content bundled. MIT software licence; runtime notices included. TMDB branding and commercial/licensing requirements remain unverified, so this is not a cleared public distribution.

Testing: private local synthetic fixtures, no real provider service or customer media tests. The development checkpoints report 274/274 C# plus 24/24 browser-state/source and 10/10 UX VM checks. Exact sanitized Windows artifact independent browser/HTTP verification is pending at package creation; see final separately supplied evidence before considering distribution. No signed installer, normal installation, actual provider interoperability, seven-day stability or production-readiness claim.

Version channel: existing public v0.3.5 updater ignores the exact nonnumeric tag v0.3.6-beta.2 (5/5 offline selection fixtures from the exact published source). Numeric prerelease tag v0.3.6 is unsafe; never publish that as a beta. Prefer an explicitly named developer SOURCE branch rather than a Release until signed normal-distribution and rights review complete. This archive is a portable x64 self-contained executable bundle, not a Store installer. It uses the existing local profile path when run normally; make your own backup and do not launch against your live profile unless an isolated upgrade/rollback verification has passed.

Do not expose plain HTTP dashboard to the internet. Test in a disposable environment using synthetic data. No claim that this candidate has passed third-party certification.

