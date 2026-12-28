# Media Archivist Linux — experimental local read-only beta 0.3.6-beta.2

This separately packaged Linux technical beta is for testers, not a production
release or a replacement for the Windows desktop edition. It serves a responsive
read-only dashboard on literal localhost with a password. It reads Jellyfin,
Sonarr and Radarr on the same Linux host, showing a limited recent library,
favourites, upcoming/missing media and transfer queue. It never writes to
providers, never fetches provider artwork or external links; serves only the approved bundled local app artwork, and never exposes a LAN
listener. No mobile, native desktop, installer, background service, updater,
persistent indexing, Watch Later, Discover, torrent integration or multi-user
features are included. Windows releases and data are independent.

## Requirements

- Linux x86-64 tested on Debian 13 with ASP.NET Core runtime 10.0.16, SDK 10.0.405.
- Use a supported Microsoft ASP.NET Core 10 runtime for your OS and architecture
  (https://dotnet.microsoft.com/en-us/download/dotnet/10.0). No runtime is bundled.
- This is portable managed IL, not a native binary; ARM64 hasn't been verified.
- All three local providers must be configured on canonical literal loopback HTTP
  addresses of the form http://127.0.0.1:PORT/ (or a canonical path prefix with
  a trailing slash). No proxy, remote addresses, HTTPS provider endpoints or
  redirects. Real provider interoperability remains unverified; begin with
  disposable local/test provider instances and synthetic media. Do not point
  this preview at an important or sensitive media library.

## Run from an interactive Bash terminal

Verify the release SHA-256, extract the archive privately and run `sha256sum -c
SHA256SUMS` inside the extracted directory. Set your local service addresses
and Jellyfin profile ID explicitly. Example addresses below are placeholders
and must be replaced with the actual local ports and profile.

```bash
export MEDIAARCHIVIST_PORT=8099
export MEDIAARCHIVIST_JELLYFIN_URL=http://127.0.0.1:8096/
export MEDIAARCHIVIST_SONARR_URL=http://127.0.0.1:8989/
export MEDIAARCHIVIST_RADARR_URL=http://127.0.0.1:7878/
read -rp 'Jellyfin profile ID: ' MEDIAARCHIVIST_JELLYFIN_PROFILE
export MEDIAARCHIVIST_JELLYFIN_PROFILE
read -rsp 'Unique dashboard password (at least 16 characters): ' MEDIAARCHIVIST_PASSWORD; echo
read -rsp 'Jellyfin read credential: ' MEDIAARCHIVIST_JELLYFIN_KEY; echo
read -rsp 'Sonarr API key: ' MEDIAARCHIVIST_SONARR_KEY; echo
read -rsp 'Radarr API key: ' MEDIAARCHIVIST_RADARR_KEY; echo
export MEDIAARCHIVIST_PASSWORD MEDIAARCHIVIST_JELLYFIN_KEY MEDIAARCHIVIST_SONARR_KEY MEDIAARCHIVIST_RADARR_KEY
dotnet app/MediaArchivist.LocalBeta.dll --serve-local
unset MEDIAARCHIVIST_PASSWORD MEDIAARCHIVIST_JELLYFIN_KEY MEDIAARCHIVIST_SONARR_KEY MEDIAARCHIVIST_RADARR_KEY
```

Open the literal address printed by the CLI, normally http://127.0.0.1:8099/,
in a modern browser on that same host. Sign in, wait for the snapshot and
use the title filter. The app takes an initial read-only snapshot and refreshes
approximately every two minutes; last-known slices can be shown with errors.
A refresh that exceeds 30 seconds keeps the last complete snapshot and reports
a warning. The library is capped to 400 recent records, favourites to 200
and other displayed groups to 400; these counts are not exhaustive totals.

Sign out when done. Press Ctrl+C to stop. Nothing persists on disk by design.
API credentials and dashboard password are passed through the process
environment, not a file or command argument. Other processes with the same
operating system account or root may be able to inspect process environments,
so use a dedicated trusted local test account. Keep credentials out of shell
history, logs, screenshots and bug reports. Do not disclose API keys in issues.
The dashboard password is stored only as a salted PBKDF2 hash in process memory.
This preview does not support storing secrets permanently.

**Do not reverse proxy, forward ports, use remote tunnels or expose the app on
the internet.** This is local HTTP, not TLS; the session cookie does not have
Secure for that reason. Authentication is single-session, 30-minute max,
with 5 failed attempts per two-minute interval and a rotating CSRF token.
It is not a security-reviewed production service.

## Verification and limitations

The exact final build passed 41/41 automated integration checks in each of three independent runs (123 checks total), using only
synthetic local Jellyfin/Sonarr/Radarr HTTP providers. Checks include actual
CLI startup, configuration refusal before network access, sign-in, session
and CSRF controls, security headers, provider snapshot projection, secret
and endpoint omission, mutation refusal, redirect denial, graceful shutdown
browser-script syntax, exact approved artwork hashes, local-only image policy and literal-localhost asset routing. No real browser render, production provider,
ARM64, third-party security assessment, long endurance test or production
installation is claimed. No Windows release or seven-day test changed. Browser test is optional via MEDIA_ARCHIVIST_BROWSER_QA=1; the available cloud browser wrapper lacked its actual Chromium executable, so this optional check is not claimed.

Reproduce with the ASP.NET Core/.NET 10 SDK, Python 3 and Node.js available.
The source builds without external NuGet packages:

```bash
dotnet restore source/LocalBeta/LocalBeta.csproj --configfile source/NuGet.Config
dotnet publish source/LocalBeta/LocalBeta.csproj --no-restore -c Release -o local-publish /p:UseAppHost=false /p:DebugType=None /p:DebugSymbols=false
python3 source/smoke_local_beta.py "$(command -v dotnet)" "$PWD/local-publish/MediaArchivist.LocalBeta.dll"
```

## License

Original upstream application source MIT (see LICENSE and UPSTREAM-LICENSING.md). The seven original mascot/icon assets are separately authorized for distribution with this app, not MIT licensed; see ARTWORK-NOTICE.md and ARTWORK-PROVENANCE.json. Third-party service logos, provider data, external artwork and runtime are excluded. No TMDB/TVmaze integration, third-party artwork or external NuGet packages.

This edition is an independent, limited Linux read-only dashboard, not the full Windows application or its 100-improvement feature set.

Source provenance: adapted from the verified Stage 5 Linux QA source archive
SHA256 22d6e68858cf998aeb889c60ed3d313eace571bde1e8eade8c71de91717cbb16
(original v0.3.5 code and later private fixes). Includes exact source needed
to reproduce this local beta. The MIT notice is preserved.
