# Controlled test target

The repository-owned `Trainer.TestTarget` exposes a small game state for development and regression tests. Build and run on Windows x64 with the .NET 10 Desktop Runtime.

```powershell
dotnet build tests/Trainer.TestTarget
.\tests\Trainer.TestTarget\bin\Debug\net10.0-windows\Trainer.TestTarget.exe
```

The window shows the target PID and six values. **Auto-step** advances the state about every two seconds. Disable it when observing one-time changes. **Step** decreases health, stamina, and ammunition while increasing gold and experience. **Increase max health** changes the maximum independently. **Reset** restores the initial state. Keep this window in the foreground to test game-scoped hotkeys.

## Headless protocol

Start `Trainer.TestTarget.exe --headless` with standard input and output redirected. The process emits `READY` once the descriptor is available. Send one command per line. `state` returns the current snapshot as JSON. `step` advances one game tick and returns a snapshot. `quit` closes the process cleanly. A snapshot contains `Health`, `MaximumHealth`, `Stamina`, `Gold`, `Ammunition`, and `Experience`. The headless target advances only on `step`.

## Layout version 1

The process publishes a descriptor to `%LOCALAPPDATA%\GameSeer\fixture\{pid}.json`. It includes `processId`, `creationFileTime` as a Windows UTC FILETIME, `layoutVersion`, and `rootAddress` as an unsigned decimal address. The root slot contains a 64-bit pointer to the fixture's data block. Both allocations belong to the fixture and their addresses can change at each launch. The fixture removes its descriptor on normal exit. Consumers must validate the process creation time and layout marker before using a descriptor, including after an unexpected termination.

| Block offset | Type | Field | Initial value |
| --- | --- | --- | --- |
| `0` | Int64 | Layout marker | `0x4753454552465831` |
| `8` | Int32 | Health | `100` |
| `12` | Int32 | Maximum health | `100` |
| `16` | Float32 | Stamina | `100` |
| `20` | Int32 | Gold | `25` |
| `24` | Int32 | Ammunition | `12` |
| `32` | Int64 | Experience | `1000` |

Use the headless snapshot to verify externally changed values from within the fixture. The pointer slot and layout marker are identity checks for this owned test program. Keep these fields unchanged during a test.
