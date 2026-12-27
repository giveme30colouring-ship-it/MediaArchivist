# MediaArchivist Windows 0.3.6-beta.1 — developer source beta

**Experimental source-only beta.** This is the tested neutral-art .NET 10 Windows
candidate. It is not a downloadable installer release or a stable update.
The existing v0.3.5 GitHub prerelease uses an older unsupported runtime; do not
use it for important or sensitive media libraries.

This separate source snapshot migrates the Windows WPF/ASP.NET Core dashboard
to .NET 10. It includes the Favourite-dialog race fix, web security improvements,
a stable-release selector that excludes draft and prerelease metadata, and
new geometric placeholder artwork replacing the excluded previous icons and
service logos. All retained source/metadata in this candidate is for development.

## Verified scope

The exact neutral-art self-contained payload built using Microsoft .NET SDK
10.0.405 and runtime 10.0.16. Windows 11 isolated synthetic browser integration
passed 27/27 checks; HTTP security passed 9/9 and the updater's selector passed
17/17 source checks. The separate, uniquely identified QA-only installer succeeded on Windows 11: all 27 installed payload hashes matched, the installed browser test passed 27/27, startup was opted out, and uninstall removed the isolated app, registry entries and shortcut. Existing production fingerprints were unchanged. The production-identity unsigned installer was built but not installed. Actual production-identity installation, upgrade/rollback, Windows 10 support and installer signing remain outstanding. The ongoing
seven-day stability test uses a different, older isolated candidate; it does
not establish stability of this edition. Live providers, physical phone
browsers and independent security review remain unverified.

## Build locally for development

Use an isolated supported Windows x64 development VM, .NET 10 SDK and Inno
Setup 6 if building a local installer. The repository's build.ps1 is optional;
if local execution policy prevents running scripts, do not disable it. Use the
normal developer prompt and the ordinary .NET build entry point:

```powershell
dotnet publish MediaArchivist.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
node browser-selftest.cjs .\publish\MediaArchivist.exe
```

This is a synthetic fixture check, not live server or installer validation.
Do not install a production-identity candidate over an existing configuration
or disable Windows security protections. Test only with disposable data and
trusted local networks. Never forward the private dashboard port to the internet.
For the supported runtime, see https://dotnet.microsoft.com/en-us/download/dotnet/10.0.

## Licensing and current beta editions

The original code uses the existing MIT license. The old artwork/icons/service
logos and promotional material are excluded, replaced by generated geometric
placeholders. No third-party media, actual credentials or data are bundled.
Service marks remain the owners' and API usage terms require separate review.
See LICENSE, LICENSING.md, THIRD-PARTY-NOTICES.md and ARTWORK-NOTICE.md.

Other beta downloads and statuses: https://mediaarchivist-beta.inspiringdeer8.chatgpt.site/
Feedback: https://github.com/giveme30colouring-ship-it/MediaArchivist/issues
Never post passwords, API keys, personal media or exploit details in public issues.
