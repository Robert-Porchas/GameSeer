# Implementation progress

GameSeer 0.2.0 is ready for local evaluation on `feat/stabilization-authoring`, based on the existing merged implementation. The bundled fixture remains the verified target. See the [roadmap](ROADMAP.md) for hosted and manual checks.

## Phase 11 · Hosted formatting failure

The [failed main run](https://github.com/Robert-Porchas/GameSeer/actions/runs/48655920141) reported end-of-line errors in `IDiagnostics.cs` and whitespace errors in `ProfileStore.cs`. A clean clone with `core.autocrlf=true` reproduced both on Windows with SDK 10.0.405. Git stored LF but checked text out as CRLF because no attributes constrained the checkout. The formatter's whitespace diagnostics replaced CRLF plus the same indentation with LF. Commit `158b3ee` adds the LF checkout rule. `git add --renormalize .` rewrote zero existing paths.

A fresh Windows clone with the same Git setting preserved LF, passed the original quality gates, and produced both ZIPs. A clean Linux clone also passed. Hosted execution of the correction is pending the next authorized push.

## Phases 12–14 · Stabilization and authoring

- Pending hotkey registrations are released on detach, and obsolete settings saves cannot remove a newer lease.
- The engine rechecks cancellation after resolving addresses. Desktop shutdown starts session cleanup promptly. Closing the trainer with an active freeze allowed the fixture to change again. The actual tray menu commands restored the same session and exited cleanly after a simulated Explorer notification. Direct selection from the Explorer notification area remains manual.
- Windows desktop automation sent 30 repeated key-down events with no key-up between them and observed exactly one experience increment. A fresh press after release produced one more increment. The physical-keyboard check remains open.
- The WPF editor creates and updates user profiles, captures executable version and SHA-256, and accepts decimal and hexadecimal address inputs. Import and export use the same validation and storage.
- A row without author verification remains preview-only. A verified row requires a successful preview after attaching. Later writes and freeze ticks check that they still resolve to the previewed address.
- Packaged Windows automation created a fixture draft, captured the native executable's version and hash, saved a hexadecimal gold offset, and previewed the value without changing it. After a fresh target launch it edited the profile's verification flag, confirmed that reattachment required a fresh preview, and applied the configured value.
- The [research guide](docs/guides/cheat-research.md), [profile template](docs/examples/game-profile.template.json), [cheat template](docs/examples/cheat-definition.template.json), and [worksheet](docs/examples/cheat-research-worksheet.md) cover the offline workflow. The external Cheat Engine UI walkthrough remains manual.

## Final checks

| Check | Result |
| --- | --- |
| `dotnet restore PersonalTrainer.sln` | Passed |
| `dotnet build PersonalTrainer.sln -c Release --no-restore` | Linux and native Windows passed with zero warnings and errors |
| `dotnet format PersonalTrainer.sln --no-restore --verify-no-changes` | Passed on both hosts |
| `dotnet test PersonalTrainer.sln -c Release --no-build -- RunConfiguration.TreatNoTestsAsError=true` | Windows passed 137. Linux passed 130 and skipped 7 Windows-only tests |
| `scripts/publish-windows.ps1` with and without `-SelfContained` | Packaged 0.2.0 locally on Windows. Both ZIPs passed `unzip -tq` |
| Windows authoring workflow | Passed UI Automation against the owned fixture |
| Tray | Minimize, monitor, restore, and exit passed using the GameSeer menu after injecting its own tray right-click notification. A direct Explorer click did not expose the menu to automation |
| Documentation | Relative links and both templates' JSON syntax checked |

Both SDKs were 10.0.405. The Windows checks used the native SDK from WSL in a clean checkout with `core.autocrlf=true`. Packaging outputs are under `artifacts/` and remain ignored by Git.

## Remaining work

- Follow the [Windows checklist](docs/guides/windows-verification.md) for the physical keyboard and Explorer tray menu checks.
- Verify the hosted Windows workflow after an authorized push.
- Qualify the first authorized offline game with a verified build, layout guard, and observations across fresh launches. Byte-pattern resolution remains deferred.
