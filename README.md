# Media Archivist native Android companion — developer beta

Generic Android companion source for opening a user-configured existing Media Archivist dashboard in the user's chosen web browser. No baked home server address, private media or credentials. No internet permission, WebView, analytics, telemetry, saved server address or separate media library. The browser manages authentication and history. Same internal package com.mediaarchivist.companion as the private prototype; a different signer cannot update a private APK. Do not install over a private signed version or uninstall it for testing.

## Build requirements

JDK 17, Android SDK Platform 35 and Build Tools, Gradle/Android Gradle Plugin (see build files). Android min API 23; target 35. With the approved toolchain installed, use Gradle assembleDebug or a controlled local unsigned build, and use appropriate developer signing only for a separate test device. Signing keys and signed private APKs are intentionally excluded from public source.

The companion validates the exact address, confirms the address in a dialog and then launches an external browser. HTTPS recommended. Explicit RFC1918 local IPv4 HTTP only on your own trusted Wi-Fi with explicit warning. Do not expose or port-forward your home server, enter reused passwords over unencrypted HTTP or bypass browser certificate checks.

The six original mascot poses are included byte-identically in Android drawable-nodpi and the application icon is the original ICO's embedded 256px PNG byte-identically. Visible brand is Media Archivist (with space). This is a developer-source branch, not a Store/Play listing, release tag, signed updater-facing APK or verified iPhone native app. See ARTWORK-NOTICE.md for separate art rights.
