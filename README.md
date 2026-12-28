# Media Archivist — v0.3.6-beta.2 developer source

**Windows x64 experimental beta, source only.** The app now displays **Media Archivist** with a real space and restores the exact original public green mascot and application icon. The internal MediaArchivist assembly/executable, configuration path, mutex, startup shortcut and GitHub repository names remain unchanged. This branch builds on the prior 100-improvement developer branch; the existing public v0.3.5 release is not replaced here.

## What changed
- The original logo and six mascot poses are byte-identical to MediaArchivist v0.3.5. Their owner approved public distribution with this app on 28 December 2026; these assets are **not** relicensed under MIT. See [artwork permission and provenance](source/ARTWORK-NOTICE.md) and [exact hashes](source/ARTWORK-PROVENANCE.json).
- Source-only Windows build retains all 100 prior improvements, including provider response guards, cache/data isolation, backup and restore hardening, update metadata safety, browser accessibility, and asynchronous state consistency.
- Neutral placeholders remain for service logos to avoid redistributing uncleared third-party brand artwork. No private/custom mascot, real media, credentials, user configuration or personal screenshots are included.

## Verified
- 274/274 cumulative synthetic .NET assertions; 24/24 browser-state/source assertions; 10/10 UX fixture assertions.
- Three independently extracted matching private x64 payloads verified 631/631 hashes per round, 99/99 browser groups and 27/27 HTTP checks. All six mascot PNGs read back byte-for-byte from the actual local app; the spaced title and manifest were checked across widths 320, 390, 768 and 1440 pixels, with all 19 pages traversed. No unhandled JavaScript errors or external page-origin requests in the isolated tests.
- Those checks used fictional local fixtures. They do not establish live-provider interoperability, signed normal installation, migration against real user data, or a completed seven-day stability run on this exact candidate. TMDB approved-logo and commercial licensing/attribution gates remain outstanding.

## Source layout and testing
[Windows source](source), [synthetic tests](tests), [MIT software license](LICENSE), [licensing scope](source/LICENSING.md), [third-party notices](source/THIRD-PARTY-NOTICES.md). A supported .NET 10 Windows desktop SDK is required. From this branch root, run `dotnet run --project tests/ProviderInteropTests.csproj`, `node tests/BrowserStateTests.cjs` and `node tests/BrowserUxTests.cjs`. Build only in an isolated disposable profile with synthetic data. Do not run a developer preview against an important live profile or expose a plain HTTP dashboard publicly.

## Distribution
No Windows release binary, installer, tag, Store submission or auto-update channel is published on this branch. Existing main and earlier developer branches and release assets remain unchanged. The older v0.3.5 updater can mistake a numeric prerelease tag such as v0.3.6 for an update, so no numeric prerelease is created. This preview is for source review and development, not production use.
