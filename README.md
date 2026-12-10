# GameSeer

GameSeer is a local Windows desktop trainer framework for explicitly selected offline, single-player games. The design uses versioned JSON profiles for reusable cheats and aims to support custom game integrations while keeping the core independent of the desktop and native APIs.

GameSeer is in initial development. The repository-owned test target is the first planned supported target. See [PROGRESS.md](PROGRESS.md) for features currently implemented and verified.

## Prerequisites

- Windows x64 for native process access and the WPF application.
- .NET 10 SDK for building and testing from source.
- Git for obtaining and developing the source.

Portable tests can also run under the Linux .NET SDK. Native tests need a Windows runtime.

## Build from source

Run these commands from the repository root.

```sh
dotnet restore PersonalTrainer.sln
dotnet build PersonalTrainer.sln --no-restore
dotnet test PersonalTrainer.sln --no-build
```

## Installation and use

During initial development, run the source build on a Windows x64 machine. Distribution instructions and the controlled-target walkthrough will be added as those features become available.

## Repository layout

| Path | Responsibility |
| --- | --- |
| `src/Trainer.Core/` | Portable contracts, profiles, sessions, and cheat execution |
| `src/Trainer.Windows/` | Win32 process, memory, and hotkey integration |
| `src/Trainer.Games/` | Built-in integrations and game-specific behavior |
| `src/Trainer.Desktop/` | WPF views, view models, and application composition |
| `tests/` | Unit and integration tests and the controlled target |
| `profiles/` and `schemas/` | Game profiles and versioned validation schemas |
| `docs/` | Architecture decisions and operational guides |

## Scope and status

GameSeer is for offline, single-player use and has no account or server requirement. Initial compatibility work uses a repository-owned target. Published compatibility for proprietary games requires testing those builds.

- [Roadmap and acceptance criteria](ROADMAP.md)
- [Verified status and next steps](PROGRESS.md)
- [Architecture overview](docs/architecture/overview.md)
- [Platform and layering decision](docs/decisions/0001-platform-and-layers.md)
- [Changelog](CHANGELOG.md)
