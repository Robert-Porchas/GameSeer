# GameSeer

GameSeer is a Windows x64 trainer framework for offline, single-player PC games. It runs locally with JSON profiles and user settings. It provides a searchable game library, process detection and attachment, typed data-memory operations, one-time set and increment actions, timed freezes, configurable global shortcuts, a system tray menu, and diagnostics.

The repository bundles **GameSeer Test Target**, an owned fixture with observable health, stamina, gold, ammunition, and experience. It is the only bundled target. The Windows package and fixture workflow were exercised on a native Windows x64 host. See [PROGRESS.md](PROGRESS.md) for detailed results and remaining checks.

## Installation

Extract a [Windows portable package](docs/guides/distribution.md) into a local folder. The framework-dependent ZIP requires the x64 .NET 10 Desktop Runtime. The self-contained ZIP includes the runtime. Start `GameSeer/GameSeer.exe` from the extracted folder.

## Build from source

Run from the repository root using the .NET 10 SDK.

```powershell
dotnet restore PersonalTrainer.sln
dotnet build PersonalTrainer.sln --no-restore
dotnet test PersonalTrainer.sln --no-build
dotnet format PersonalTrainer.sln --no-restore --verify-no-changes
```

Start `src/Trainer.Desktop/bin/Debug/net10.0-windows/GameSeer.exe` on Windows x64. The fixture executable builds to `tests/Trainer.TestTarget/bin/Debug/net10.0-windows/Trainer.TestTarget.exe`. Linux supports cross-building the solution and running portable tests. Windows-specific tests require a Windows x64 host that permits locally built assemblies.

## Use the controlled target

1. Start GameSeer and the fixture, then select **GameSeer Test Target**. Choose its detected PID and select **Attach**.
2. Select **Preview** on the cheat row you want to use. Set a value in the row and select **Apply**, or switch **Freeze health** on. The fixture's **Step** and **Auto-step** controls let you observe the changes.
3. After previewing the corresponding rows, bring the fixture to the foreground and press `Ctrl+F1` to toggle health or `Ctrl+F2` to set gold. Edit the shortcut field and save to change either binding.
4. Use **Disable all cheats** or `Ctrl+Shift+F11` to stop freezes. The detach and exit paths release session resources.

Settings default to `%LOCALAPPDATA%\GameSeer\settings.json`, with user profiles in its `profiles` subfolder. The profile folder can be changed in **Settings**. Import and export use JSON profile files. Keep any artwork next to the profile.

## Repository layout

| Directory | Responsibility |
| --- | --- |
| `src/Trainer.Core/` | Portable contracts, schemas, settings, sessions, and cheat execution |
| `src/Trainer.Windows/` | Win32 process, memory, and hotkey integration |
| `src/Trainer.Games/` | Fixture integration, compatibility, and profile binding |
| `src/Trainer.Desktop/` | WPF views, view models, and application composition |
| `tests/` | Unit and integration tests and the controlled target |
| `profiles/`, `schemas/` | Bundled profiles and validation schemas |
| `scripts/`, `.github/workflows/` | Local packaging and Windows CI |

The supported platform is native Windows x64. Compatibility uses exact executable file versions, an optional SHA-256 allowlist, and a target layout check. Configured shortcuts may be reserved by Windows or another application. Choose **New profile** to enter researched cheats, **Import Cheat Engine table** to start from supported `.CT` entries, or **Copy profile** to practice with the bundled fixture. Save new cheats as unverified and use **Preview all** after attaching to check the readings across fresh launches. Edit the profile to mark cheats you have verified, then preview again after each attachment to enable the verified actions. After an update, use **Check game update** while detached to inspect the running build and optionally start a separate draft. [Profile editor and walkthrough](docs/guides/profile-authoring.md).

- [Research your first cheat](docs/guides/cheat-research.md)
- [Reusable research worksheet](docs/examples/cheat-research-worksheet.md)
- [Controlled target](docs/guides/controlled-target.md)
- [Windows verification checklist](docs/guides/windows-verification.md)
- [Architecture overview](docs/architecture/overview.md)
- [Roadmap](ROADMAP.md)
- [Changelog](CHANGELOG.md)
