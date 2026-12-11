# GameSeer contributor instructions

GameSeer is a local Windows x64 trainer framework for explicitly selected offline, single-player games. Develop and verify against the repository-owned test target. Keep memory access limited to data operations through ordinary operating system APIs. The project excludes anti-cheat bypasses, stealth, multiplayer cheats, and modification of other trainers.

## Architecture and conventions

- `src/Trainer.Core` owns portable contracts, profile models, session lifecycle, and reusable cheat behaviors.
- `src/Trainer.Windows` owns Windows process discovery, native handles, memory operations, and global hotkeys.
- `src/Trainer.Games` provides built-in game integrations and game-specific registrations.
- `src/Trainer.Desktop` composes services and presents an original WPF interface using MVVM.
- `tests/Trainer.Core.Tests` covers portable logic. `tests/Trainer.Windows.Tests` and `tests/Trainer.IntegrationTests` cover native behavior where supported. `tests/Trainer.TestTarget` is the controlled executable.
- `profiles/` holds data-only profiles. `schemas/` holds versioned JSON Schemas. `scripts/` holds build or packaging automation.
- Use C# with nullable reference types and descriptive names. Follow `.editorconfig` and project compiler settings. Keep Windows and WPF dependencies out of Core.
- Use structured diagnostics, cancellation for long-running work, and explicit ownership of disposable processes, handles, and registrations. Keep background loops bounded and observable.

## Build and verification

From the repository root, use .NET 10 SDK:

```sh
dotnet restore PersonalTrainer.sln
dotnet build PersonalTrainer.sln --no-restore
dotnet test PersonalTrainer.sln --no-build
dotnet format PersonalTrainer.sln --no-restore --verify-no-changes
```

Git checks out text using LF on all hosts. When reviewing a formatting failure, check `git ls-files --eol` and reproduce it in a fresh checkout. Run portable tests on Linux when practical. A Windows x64 host is required to execute Win32 and WPF paths. A .NET Windows SDK invoked from WSL can provide native execution when Windows interop works. Record actual commands, passed and failed tests, skips, and remaining manual checks in `PROGRESS.md`. Include tests for changed behavior, especially disposal, cancellation, configuration validation, and repeated attachment.

## Game support

Begin with target identity, verified compatible builds, and observed state layout. Exercise the profile across separate launches. Keep profile input data-only and validate it before activation. Implement custom behavior in the game integration layer only when the shared cheat types are insufficient. Use the controlled target and authoring templates when real-game evidence is unavailable. Record all verified versions and sources for offsets or other target-specific values. Keep new cheat drafts unverified and require a successful read-only preview in each attached session before enabling writes. Follow the [authoring guide](docs/guides/profile-authoring.md) and run the [Windows verification checklist](docs/guides/windows-verification.md).

## Git and recovery

Read `ROADMAP.md` and `PROGRESS.md` at the start of each phase. Inspect current changes before editing, stage scoped paths, review the staged diff, and preserve unrelated user changes. Make small Conventional Commits with relevant tests and keep the solution buildable at commit boundaries where practical. Keep build outputs, machine-local settings, credentials, and proprietary game files out of Git. Existing history and remotes need explicit authorization for history rewrites or pushes. At each meaningful checkpoint, update `PROGRESS.md` with evidence, blockers, and the next implementation task.
