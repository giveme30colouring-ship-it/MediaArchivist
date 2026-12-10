# Feedback and beta testing

Use the [issue chooser](../../issues/new/choose) to report a bug, suggest a feature, or submit structured beta feedback. The development repository remains private until the release gates are met. Public links will be provided with the public beta.

## Testing both interfaces

Test the Windows desktop application and browser dashboard independently. Start with a disposable library for any watched-status, favourite or Sonarr/Radarr additions. Use synthetic screenshots where possible. Report the exact version, OS/browser, steps, expected and actual behaviour. Include hardware and approximate library size if relevant.

## Privacy and security

Do not post credentials, cookies, API keys, private URLs, identifying media titles or raw logs. Review the [security notes](SECURITY.md) before reporting vulnerabilities. A dedicated private reporting address is not configured yet; do not publish vulnerability details in an issue. Public security reporting must be configured before launch.

No automatic feedback upload or telemetry is required. The application records local stability/health data. Submitting a report is voluntary. Public feedback should contain only information the tester is willing to publish.

## Triage

- Security / data loss / access control: release blocker; investigate privately.
- Install failures / crashes / broken core features: high priority.
- Functional bugs: reproduce against an isolated test environment and fix in a tested build.
- Appearance, accessibility and feature suggestions: group duplicates and prioritise after core reliability.

Feedback is not a promise of a particular fix or release date. Do not request tester credentials or remote access to their production systems.
