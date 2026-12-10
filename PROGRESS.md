# Implementation progress

Phase 0 is complete. Phase 1 code and tests are committed, with native checks pending. Phase 2 is in progress on `feat/personal-trainer`, based on `13d9229`.

- GameSeer uses .NET 10, WPF and Win32 on Windows x64, and a portable Core. See the [platform decision](docs/decisions/0001-platform-and-layers.md).
- Sessions bind PID, creation time, executable identity, and native x64 architecture. A bounded poll detects exit and cancellation. The native connection owns a safe process handle.
- The memory contract and checked module-relative and pointer arithmetic are implemented and covered by portable tests.
- Host development uses Ubuntu 26.04 x64 under WSL2 and Git 2.53.0. Windows command interop returned `10.0.26300.10248`. User-local Linux and Windows SDKs are 10.0.405. The Linux SDK uses user-local ICU.

| Command | Latest result |
| --- | --- |
| `dotnet build PersonalTrainer.sln` | Phase 0 Linux cross-build passed with zero warnings and errors |
| `dotnet test PersonalTrainer.sln --no-restore` | Phase 1 Linux run passed three portable tests, skipped two Windows tests, and found no integration tests yet |
| `dotnet test tests/Trainer.Core.Tests --no-restore` | Phase 2 portable run passed five tests |
| `dotnet test PersonalTrainer.sln` on Windows | Pending complete Windows SDK extraction. An attempted run during extraction failed on missing SDK files |

Next, finish the Windows data-memory service and controlled target, run native process and fixture tests, and implement cheat execution. See the [roadmap](ROADMAP.md).
