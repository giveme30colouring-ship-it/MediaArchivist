# MediaArchivist security notes (experimental beta)

The dashboard handles private media-library data and credentials. Treat it as a trusted-network application, not an internet-facing service.

- Use a unique administrator browser password and optional distinct read-only password. Read-only access can see private library and monitoring data, but all API POST operations are rejected. Share only with trusted people.
- Sessions expire after eight hours; settings changes invalidate sessions. Cookies use HttpOnly and SameSite Strict; HTTPS proxy access uses Secure cookies.
- Requests use CSRF checks and origin validation. Sign-in attempts are rate limited. API endpoints require authentication except for the login page and public app manifest/icon branding.
- Windows DPAPI protects server API keys (and any retired private GitHub update token saved by v0.3.5) under the current Windows account. The next source candidate does not use GitHub credentials for public release checks or downloads; saving update preferences removes the retired token from the app. Keep backups private; do not commit configuration, logs, library index, requests or history.
- Browser HTTP is not independently encrypted. Use a trusted LAN/VPN or properly configured HTTPS reverse proxy. Do not forward the listener to the public internet.
- Direct media additions are off by default, require administrator access and an explicit confirmation, and are checked against live ownership again.
- Update checks are optional. Release asset SHA-256 is checked against GitHub metadata; unsigned installers still require explicit execution approval. Hash checks are not a substitute for code signing.
- Security tests are preliminary, not an independent audit. Report concerns privately to the repository owner; avoid posting credentials or private library contents in issues.

## v0.3.3 hardening
Nonce-based script policy; cross-origin and opaque-origin writes rejected; same-origin referrer policy; CSRF token retained between same-browser tabs; prior session revoked on successful re-login. Browser integration tests passed. NuGet scan reported no vulnerable packages from configured sources; this is not an audit of the complete self-contained runtime or application.
