# Architecture overview

GameSeer is composed at the Windows desktop application boundary. Core defines contracts and reusable behavior and can be tested with alternate implementations.

| Component | Role | Dependencies |
| --- | --- | --- |
| Trainer.Core | Process and memory contracts, session and cheat lifecycles, JSON profiles and preferences | .NET, JsonSchema.Net |
| Trainer.Windows | Win32 process, memory, and hotkey adapters | Core, Windows APIs |
| Trainer.Games | Built-in target registrations and game-specific implementations | Core |
| Trainer.Desktop | WPF views, view models, settings, and application composition | Core, Windows, Games |

## Session lifecycle

The library associates a validated profile with an executable identity. A user selects the target process, the Windows adapter checks process identity and acquires a lifetime handle, the application verifies the executable and expected layout, and the application retains a session for that specific process instance. Session and cheat cancellation propagate on process exit, detachment, or application shutdown. Session ownership controls cleanup of persistent work and native resources.

## Cheat execution

One-time actions complete after modifying a value. Persistent actions use a cancellable interval and permit only one active loop per cheat and session. The user can stop every active action through the emergency control. A target's identity and verified data layout determine whether its actions are available.

## Profiles and extensions

Profiles are versioned, declarative JSON. Validation checks syntax, schema version, executable and compatibility metadata, and allowed cheat configuration. Game-specific code lives in a shipped integration and uses the same lifecycle contracts as reusable cheat behaviors. The repository-owned target provides a documented way to exercise these contracts with known values.

The WPF editor saves new or revised profiles through the same validation and atomic storage used for imports. A cheat's optional verification flag records an author's attestation. The desktop requires both the attestation and a typed read-only preview in the current session before enabling an action or its shortcut. Writes resolve and guard the address again and must match the preview. A move stops the action or freeze until a new preview succeeds.

## Local state and hotkeys

The settings store atomically replaces a versioned per-user JSON file. Reassigning a live hotkey reserves the replacement while the previous binding stays active until persistence succeeds. Game bindings check the foreground PID and are released when their session ends. The emergency shortcut remains available with the application open. The Windows adapter owns registration leases on the WPF dispatcher thread.

## Distribution

The Windows build creates a multi-file framework-dependent or self-contained ZIP for native x64. The trainer and fixture publish to separate directories. The packaged executable's version, the profile schema version, and the fixture layout version evolve independently.
