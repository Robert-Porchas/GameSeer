# Changelog

## 0.2.0 · Unreleased

- Enforced LF in Git checkouts so Windows and Linux use the same formatting policy.
- Release pending shortcut leases on detach and stop cheat work earlier on shutdown.
- Create and edit user profiles in the desktop editor. Browse to capture executable version and SHA-256, and enter module-relative and pointer addresses in decimal or hexadecimal.
- Preview live values before enabling writes. Explicitly unverified and legacy cheats remain preview-only until the author verifies them.
- Added a beginner research guide and worksheet for authorized offline targets.
- Import supported Cheat Engine table entries as editable, unverified profile drafts.
- Check a running game's build, layout guard, and stored cheat addresses with a read-only report. Create a separate draft for the observed build.
- Preview all inactive cheats in an attached session with a read summary and per-row feedback.

## 0.1.0

- Established the .NET 10 trainer architecture, dark WPF library, and controlled Windows test target.
- Added process-scoped data-memory access, module and pointer resolution, one-time actions, and cancellable freezes.
- Added versioned JSON profiles, imports and exports, executable and layout compatibility checks, and configurable global shortcuts.
- Added persisted settings, system sounds, diagnostics, and tray controls.
- Added Windows CI and framework-dependent and self-contained portable packaging.
- Verified the native Windows test suite and the packaged trainer workflow against the owned target.
