# Architecture overview

GameSeer is composed at the Windows desktop application boundary. Core defines contracts and reusable behavior and can be tested with alternate implementations.

| Component | Role | Dependencies |
| --- | --- | --- |
| Trainer.Core | Process and memory contracts, session and cheat lifecycles, profile validation | .NET |
| Trainer.Windows | Win32 process, memory, and hotkey adapters | Core, Windows APIs |
| Trainer.Games | Built-in target registrations and game-specific implementations | Core |
| Trainer.Desktop | WPF views, view models, settings, and application composition | Core, Windows, Games |

## Session lifecycle

The library associates a validated profile with an executable identity. A user selects the target process, the Windows adapter checks compatibility and acquires the necessary handles, and the application retains a session for that specific process instance. Session and cheat cancellation propagate on process exit, detachment, or application shutdown. Session ownership controls cleanup of persistent work and native resources.

## Cheat execution

One-time actions complete after modifying a value. Persistent actions use a cancellable interval and permit only one active loop per cheat and session. The user can stop every active action through the emergency control. A target's identity and verified data layout determine whether its actions are available.

## Profiles and extensions

Profiles are versioned, declarative JSON. Validation checks syntax, schema version, executable and compatibility metadata, and allowed cheat configuration. Game-specific code lives in a shipped integration and uses the same lifecycle contracts as reusable cheat behaviors. The repository-owned target provides a documented way to exercise these contracts with known values.
