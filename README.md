# Archivist · v0.3.6-beta.2 developer source

Formerly MediaArchivist; this branch is a **source-only experimental beta** for Windows x64. It is separate from the published v0.3.5 release. No installer, binary download, Store submission, or automatic-update release is published here. The application assembly, data location, mutex and repository identities are deliberately preserved for compatibility.

## What's changed
This cumulative branch includes 100 numbered improvements to provider-response validation, scoped data and artwork, local preferences and backup/restore safeguards, update metadata validation, browser accessibility, navigation, discovery, monitoring and transfer handling.

## Verification and limitations
- 274/274 synthetic .NET helper/regression assertions, 24/24 browser-state/source assertions and 10/10 browser UX VM checks passed.
- The matching private neutral-art Windows x64 candidate passed three independently extracted browser/HTTP fixture rounds (93 browser groups and 27 HTTP checks), all 19 dashboard pages at 320, 390, 768 and 1440 pixels, no unexpected page-origin requests or unhandled JavaScript errors.
- These are local fictional-data fixtures, not proof of real Jellyfin/Sonarr/Radarr/TMDB interoperability, actual user-profile migration, signed installer/Store certification, or seven-day stability for this exact candidate.
- TMDB provider access is optional and requires appropriate API credentials, licensing and attribution. No TMDB logo is bundled; approved-logo and commercial-licensing review remain outstanding. The offline fixture does not request external artwork.
- Synthetic neutral geometric placeholder images are included solely to build this review candidate. No original personal mascot, original service logos, private media, user configuration, credentials or screenshots are included.

## Source layout
- [source](source) — the Windows .NET 10 WPF and browser dashboard source.
- [tests](tests) — synthetic tests, using fictional state and local loopback fixtures.
- [MIT license](LICENSE) applies to the original software code; see [licensing scope](source/LICENSING.md), [artwork notice](source/ARTWORK-NOTICE.md) and [third-party notices](source/THIRD-PARTY-NOTICES.md).

Use a disposable Windows test profile; **do not run against an existing real media profile or expose an HTTP dashboard to the public internet.** A .NET 10 Windows SDK is required to build the source. From the repository root, run `dotnet run --project tests/ProviderInteropTests.csproj` and `node tests/BrowserStateTests.cjs` / `node tests/BrowserUxTests.cjs` for the local synthetic tests. See the historical notes in source/ for context, not as instructions to install this development build over an existing version.

## Release channel
This is a named developer-source branch only. No new tag or Release has been created. Existing stable/beta release assets, main and other branches are unchanged. Please do not create a numeric beta release tag such as v0.3.6; the older updater can mistake that for an update. Normal distribution remains gated by the rights, live-provider and signed-install checks above.
