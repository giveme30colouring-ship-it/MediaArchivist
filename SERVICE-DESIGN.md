# Windows service — implementation design, not deployed

The existing WPF application owns polling, browser hosting, cached library data, configuration and DPAPI current-user credentials. It cannot safely be registered as a Windows service unchanged.

Proposed architecture:
1. Extract service adapters, library index, ownership checks, monitoring, browser host, authentication and storage into a UI-independent shared .NET worker.
2. Install a Windows service running under a dedicated low-privilege service identity. Use a restricted data directory and service-owned credential protection. Provision secrets through a local authenticated administrative channel; do not copy plaintext passwords or use automatic Windows sign-in.
3. Connect the WPF UI over a local ACL-restricted named pipe or equivalent authenticated IPC. The service is the single writer of indexes, history, requests and configuration. Maintain existing browser authorization boundaries.
4. Make the installer explicitly opt-in to service mode and elevation. Keep desktop-only mode available and support migration/rollback without exposing credentials.
5. Test before-login boot, service recovery, shutdown, restart, Windows account changes, upgrade/uninstall, firewall restrictions and failure of dependent services on a disposable Windows VM.

Until implemented and tested, after-sign-in startup is the supported mode.
