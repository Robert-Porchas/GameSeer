# Implementation progress

Phase 0 is complete. Phases 1–3 are implemented, with Windows runtime acceptance blocked. Phase 4 is in progress on `feat/personal-trainer`.

- Scoped process discovery and identity checks, safe process handles, attachment and exit monitoring.
- Typed Windows memory operations, module resolution and checked pointer paths. Writes preflight committed, writable data memory. The page state can change concurrently inside the target.
- Repository-owned WPF fixture with a deterministic headless protocol and documented layout. See the [controlled target guide](docs/guides/controlled-target.md).
- One-time set and increment, repeatable freeze engine, synchronized transitions, and emergency disable-all. Native tests cover the controlled target, including writes and shutdown.

| Command or check | Latest result |
| --- | --- |
| Linux `dotnet build PersonalTrainer.sln` | Phase 2 passed with zero warnings and errors |
| Linux `dotnet test tests/Trainer.Core.Tests --no-restore` | Phase 3 passed 34 tests |
| Windows x64 SDK 10.0.405 `dotnet test PersonalTrainer.sln` | Phase 2 projects compiled. Application Control blocked newly built test DLLs during discovery with `0x800711C7`; no native tests ran |
| Native `Trainer.TestTarget.exe --headless` | Application Control blocked the generated fixture DLL with `0x800711C7` before `READY` |

The host is Ubuntu 26.04 x64 under WSL2 with Git 2.53.0 and Windows interop. Linux and Windows .NET SDKs are user-local 10.0.405. Linux needs user-local ICU. Reproduce native checks on a Windows x64 host that authorizes local application builds.

Next, finish the versioned profile loader, bundled fixture profile, and configuration-driven cheat creation. See the [roadmap](ROADMAP.md) and [platform decision](docs/decisions/0001-platform-and-layers.md).
