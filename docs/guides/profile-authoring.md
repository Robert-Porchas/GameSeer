# Author a GameSeer profile

Use profiles for data changes in explicitly selected, offline, single-player processes you are authorized to inspect. The [bundled controlled profile](../../profiles/controlled-target.json) is the working example. The [game profile template](../examples/game-profile.template.json) contains invalid placeholders so it stays out of the library until you supply verified target details.

## Use the profile editor

Choose **New profile** in the library while detached. Select **Edit profile** to update a user profile or **Copy profile** to use a bundled profile as a starting point. The editor validates JSON-compatible data before saving. An existing profile keeps its ID. If its file changed while the editor was open, reload before saving again.

Use **Browse** next to **Executable name** to capture the exact file version and SHA-256 fingerprint. Enter one version or fingerprint per line when you have tested multiple builds with the same layout. The editor accepts decimal or `0x` hexadecimal addresses and signed pointer offsets such as `-0x8`. Use comma-separated offsets in traversal order.

Save a draft and attach to the matching process. Click **Preview** in a cheat row or **Preview all** above the cheat list. Both check the layout, resolve addresses, and read the current typed values, including for unverified rows. **Preview all** skips running freezes and reports how many rows succeeded, failed, or were skipped. Each row shows its value and address or its read error.

Once you have verified a cheat across fresh launches, detach and check **I verified this cheat on fresh launches** in the editor. After each attachment, preview the verified row individually or as part of a batch to enable its actions and game shortcut for that session. The preview is a snapshot. Each action and freeze tick repeats the layout check and verifies the address still matches the preview. If the address moves, preview it again before writing.

The optional per-cheat `verified` field represents the author's attestation. A missing flag or `false` leaves a cheat in preview-only mode. Editing its address, type, value, or action in the editor clears the flag. Editing the profile's executable identity or guard clears every flag. Use the [research guide](cheat-research.md) and [worksheet](../examples/cheat-research-worksheet.md) to record your evidence.

## Identify the supported build

Start with the executable basename, including `.exe`, and one or more exact file version strings from builds you have tested. GameSeer compares `compatibility.fileVersions` with the executable's Windows file version. If you also supply `compatibility.sha256`, the executable must match a SHA-256 fingerprint from that list as well. SHA-256 entries use 64 hexadecimal digits and are matched without regard to case. Record the executable path, version, and digest in your test notes because distinct builds can share a version string.

Collect version and digest from the exact executable you intend to run. [Microsoft Get-FileHash documentation](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.utility/get-filehash).

```powershell
$target = (Get-Item -LiteralPath '.\path\to\your-tested-target.exe')
$target.VersionInfo.FileVersion
(Get-FileHash -LiteralPath $target.FullName -Algorithm SHA256).Hash
```

## Specify and guard an address

A module-based address contains a loaded module's filename, a nonnegative integer `rootOffset` relative to its image base, and an `offsets` array. Compute the address as follows.

1. Add `rootOffset` to the module base. The initial data value or pointer must fit inside the module image.
2. For each element in `offsets`, in order, read an unsigned 64-bit pointer at the current address and add that element to the pointer to get the next address.
3. Interpret the resulting address as the configured numeric type. An empty `offsets` array makes the module-relative root the data address directly.

Offsets are signed 64-bit JSON integers. Use decimal JSON numbers for offsets and guard values. There are up to 16 pointer steps per address. Pointer arithmetic rejects null pointers, arithmetic overflow, and addresses outside the positive signed 64-bit range. The Windows adapter checks the requested write fits in committed, writable data memory.

Every module-based cheat requires a module-based `compatibility.layoutGuard`. Provide an independently verified layout address and the unsigned 64-bit value expected there. GameSeer reads and compares the guard at attachment and before resolving the cheat address for each operation, including every freeze tick. A mismatch prevents the operation. Choose a stable layout marker that describes the expected data layout and stays unchanged by gameplay and trainer actions. The target can still change its own memory between reads and writes.

The `fixture` provider is reserved for `Trainer.TestTarget.exe`. It verifies a descriptor tied to that process instance and checks the fixture layout marker. Its address has exactly one documented field offset, with the field's matching type. Use the descriptor mechanism for fixture research even when memory addresses change between launches. [Controlled target layout and protocol](controlled-target.md).

## Define actions and shortcuts

| `kind` | Behavior |
| --- | --- |
| `set` | Replace a value once |
| `increment` | Add the configured amount once |
| `freeze` | Write the configured value immediately and then at each interval until disabled |

A freeze can specify `freezeIntervalMs` as an integer from 20 to 60,000. The default is 100 ms. Use an interval suited to how frequently the target changes the value. Provide `value` as a JSON string with an invariant-format number within the type's range. Supported types are `byte`, `sbyte`, `int16`, `uint16`, `int32`, `uint32`, `int64`, `uint64`, `float32`, and `float64`. Floating-point values must be finite. The decimal separator is a period.

Use stable IDs of at most 64 characters made of lowercase ASCII letters, digits, and hyphens between nonempty segments. Profile IDs are unique across the library. Cheat IDs are unique within a profile. Keep IDs stable across updates so local shortcut preferences still apply.

A profile can supply a default `hotkey` for each cheat. Use F1 through F24, excluding F12, or use an ASCII letter or digit with a modifier. Supported modifier names are `Ctrl`, `Alt`, `Shift`, and `Win`. For example, use `Ctrl+F1` or `Ctrl+Shift+G`. Default shortcuts must be unique within the profile after normalization. The emergency chord and other running applications can also cause registration conflicts. GameSeer reports those conflicts when registering the shortcuts.

## Load, import, and export

Save the finished profile as UTF-8 JSON with `schemaVersion` set to `1`. The loader accepts files up to 256 KiB, JSON nesting up to 24 levels, and 1 to 128 cheats. Duplicate JSON properties and properties outside the schema are rejected. Use the schema for the complete field and limit definitions. [Game profile v1 schema](../../schemas/game-profile-v1.schema.json).

- **Import** in the library validates the JSON and saves a copy in the configured user profile directory. Duplicate profile IDs cannot replace existing profiles. The default directory is `%LOCALAPPDATA%\GameSeer\profiles`.
- **Export** saves the selected profile as JSON. User shortcut preferences live in application settings and are separate from the profile's default bindings.
- For optional artwork, set `artwork` to a local image filename such as `cover.png`. Place that file next to the loaded profile. Import and export transfer JSON, so copy the image separately.
- Select **Diagnostics** to see profile load errors. Attach to the selected process to check build compatibility and layout. Run each cheat with a known starting value and observe the intended field and nearby related values.

## Import a Cheat Engine table

1. While detached, select **Import Cheat Engine table** in the library and open your `.CT` file. GameSeer opens supported entries in a new, unsaved profile. Read the skip reasons in the editor.
2. Enter a unique profile ID and a display name for the game. Use **Browse** to select the exact game executable and capture its version and SHA-256. Fill in an independently verified [layout guard](#specify-and-guard-an-address).
3. Check each imported address and data type. The draft starts with unverified **Set** actions and a placeholder value of `0`. Enter your intended value and choose **Set**, **Increment**, or **Freeze**. Add a shortcut if needed. Save the draft after checking the imported details.
4. Launch the game, select its profile and process, and click **Attach**, then **Preview all**. Compare the reads with the values you observed through gameplay. Repeat across fresh game launches before attesting to individual cheats in the editor. Preview again after attaching with the saved verification flags.

The importer supports the **Byte**, **2 Bytes**, **4 Bytes**, **8 Bytes**, **Float**, and **Double** entries whose addresses start with a literal `.exe` or `.dll` module name. For example, `"ExampleGame.exe"+1A2B` specifies the hexadecimal root offset `0x1A2B`. Integer entries follow the table's signed display setting. Confirm the actual data type and signedness during review. The importer converts the stored pointer offset order to GameSeer's traversal order. Check the resulting path against your observations. [Cheat Engine address syntax](https://wiki.cheatengine.org/index.php?title=CEAddressString).

Scripts, code entries, raw addresses, symbolic or computed addresses, and unsupported data types are skipped. Table shortcuts and activation state are ignored. Imports accept up to 4 MiB and carry over up to 128 supported entries. For the bundled test target's process-specific descriptor, use **Copy profile** and the [fixture address provider](controlled-target.md).

## Observe the controlled fixture with Cheat Engine

This exercise uses the repository-owned fixture and Cheat Engine as an observer. Change values using the fixture window or a GameSeer action. [Cheat Engine process picker](https://wiki.cheatengine.org/index.php?title=Help_File%3ASelect_Process) and [manual address list](https://wiki.cheatengine.org/index.php?title=Help_File%3AAddressCheat_List).

1. Build and run `Trainer.TestTarget.exe` on Windows. Disable **Auto-step** and record the PID shown in the fixture window. Read the descriptor for that PID and confirm its layout version.
2. In Cheat Engine's process picker, select the fixture instance with that PID. Add a manual pointer record with type **4 Bytes**, the descriptor's `rootAddress` converted from decimal to hexadecimal as its base address, and the single hexadecimal offset `8` for health. The base is the pointer slot. The fixture guide records the other field types and offsets.
3. Read the health value in the address list and compare it with the fixture window. Press **Step**, then press **Reset** and check that both displays agree after each change.
4. Close the fixture and launch a fresh instance. Select its PID and update the observation record with the new descriptor's root address. Verify that the same field offsets and types match. Record the file version and digest with the layout observations.
5. Run the GameSeer profile on this fresh instance. Verify one-time actions, freezing, disable-all, and cancellation when the target exits. Keep the fixture's pointer slot and layout marker unchanged throughout.

## Validate after a target update

1. Run the updated game. While detached, select the current profile and running PID, then choose **Check game update**.
2. Compare the observed file version and SHA-256 against the profile allowlists in the report. Distinct builds can share a version string. A profile without a fingerprint allowlist cannot detect that difference by version alone.
3. Review the layout result and the read for each stored cheat. A failed layout check skips cheat reads. A successful read shows that the address was readable at that moment. Compare the value with the game during verification to confirm it is the intended field.
4. Choose **Create update draft** to open a separate profile with the observed build's exact version and fingerprint. The editor copies the guard and addresses for review and marks every cheat unverified. Fix any outdated details and save only when the draft is ready to test. The original profile stays available for its supported builds.
5. Recheck the guard, paths, types, and observed values on the new build in at least two separate launches. Use **Preview all** after each attachment. Once a cheat is verified, start from a known state, apply it, and observe the intended and nearby fields. For a freeze, verify that toggling it off, disabling all cheats, and exiting the game each stop it. Record the results in the [worksheet](../examples/cheat-research-worksheet.md).

Run the controlled native test suite on a Windows x64 host that permits local application builds.

```powershell
dotnet test tests/Trainer.IntegrationTests
```

## Add compiled behavior when a profile is insufficient

Implement `ICheatBehavior` in `Trainer.Games` for a verified game that needs behavior beyond the built-in actions. `Execute` is one synchronous operation on the supplied `IMemoryService`, resolved address, and `CheatValue`. Return a null `RepeatInterval` for a one-time action or a supported interval for repeated execution. The engine owns timing, cancellation, serialized memory operations, and failure reporting. Keep address checks in the guarded resolver and keep each operation bounded.

Wire the compiled behavior into the `ProfileCheats` factory for the specific validated profile and cheat IDs, retaining the build and layout checks. Exercise the behavior with a fake memory service and a permitted target. JSON imports contain data and can select the defined action kinds. Adding compiled behavior requires building the application. [Cheat behavior contract](../../src/Trainer.Core/Cheats/CheatDefinition.cs) and [definition factory](../../src/Trainer.Games/Profiles/ProfileCheats.cs).

Byte-pattern resolution is deferred. The controlled fixture publishes a layout descriptor, and there is no verified target that requires a byte-pattern resolver.
