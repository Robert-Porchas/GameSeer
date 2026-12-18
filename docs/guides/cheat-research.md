# Research your first GameSeer cheat

Start with a single value you can change through normal gameplay and observe directly, such as a gold counter. Use the bundled fixture to learn the workflow, then repeat it on an offline, single-player build you are authorized to inspect. Keep Cheat Engine in observation mode and make the changes used for scanning through the target's normal controls. Record observations in the [research worksheet](../examples/cheat-research-worksheet.md).

## 1. Find the value and its type

1. Launch `Trainer.TestTarget.exe`, turn off **Auto-step**, and note the displayed PID and current **Gold**. **Reset** restores gold to 25. In Cheat Engine's process picker, select the matching PID.
2. Select **Exact Value** and **4 Bytes**, enter the displayed gold value, and select **First Scan**.
3. Click **Step** in the fixture. Enter the new gold value in Cheat Engine, then select **Next Scan**. Repeat with different current values. Add a candidate to the address list and watch it through one more step and a reset. Record whether it follows both changes.
4. For another target, begin with its documented field type when available. For a visible whole number, **4 Bytes** is a starting hypothesis. For a fractional amount, try **Float** or **Double** in a new scan. Compare multiple observations and account for the game's display rounding. If an exact number is unavailable, use **Unknown Initial Value**, then filter for changed or unchanged values as you operate the target. [Cheat Engine scan settings](https://wiki.cheatengine.org/index.php?title=Help_File%3AMemory_scan_settings).

| Cheat Engine type | GameSeer types |
| --- | --- |
| Byte | `byte`, `sbyte` |
| 2 Bytes | `uint16`, `int16` |
| 4 Bytes | `uint32`, `int32` |
| 8 Bytes | `uint64`, `int64` |
| Float | `float32` |
| Double | `float64` |

Pick signedness from the field's documented format or observed value range. Positive values within the shared range can read the same either way. The fixture's gold is an `int32`. A single matching value can be a copy or an unrelated counter. Compare each candidate through several independent changes before recording a type and field address. [Controlled test target layout](controlled-target.md).

## 2. Check whether the address moves

Record the address and PID. Close the target completely, launch it again, select the new PID in Cheat Engine, and rediscover the value. Compare the old and new field addresses. If the addresses differ, record whether the same module basename and relative offset still lead to the correct value. Module load bases can change between launches. A recurring absolute address alone provides limited evidence, so confirm the candidate again after loading or resetting the relevant game state. [Cheat Engine address list](https://wiki.cheatengine.org/index.php?title=Help_File%3AAddressCheat_List).

## 3. Verify a persistent path

For the fixture, open `%LOCALAPPDATA%\GameSeer\fixture\{pid}.json` for the current PID. Its `rootAddress` is the decimal address of a pointer slot. Add a manual pointer record in Cheat Engine using that address converted to hexadecimal, one hexadecimal offset `14` for gold, and type **4 Bytes**. The offset is `0x14`, or 20 in decimal. Compare the record with the fixture after **Step** and **Reset**. On a fresh launch, use the new descriptor and repeat the same observations. The descriptor is the fixture's process-specific root. [Manual address and pointer records](https://wiki.cheatengine.org/index.php?title=Tutorials%3AAdd_address_to_list).

For a new target, a field that reliably resolves directly at `module base + field offset` can use an empty pointer list. For a dynamic field, start with a module-relative root documented by the build when that information is available. Cheat Engine also supports finding candidate paths by right-clicking the observed address and selecting **Pointer scan for this address**. Save the results, fully restart the target, rediscover the field for the new PID, and use **Pointer scanner → Rescan memory** with the new address. Repeat across fresh launches and relevant gameplay states. Keep a path with a named module root only after it follows the intended value independently of the original scan. [Cheat Engine pointer scan](https://wiki.cheatengine.org/index.php?title=Help_File%3APointer_scan).

Record offsets in traversal order. Start at the module base plus the root offset. For each listed offset, read a 64-bit pointer at the current address and add the offset to that pointer. Read the typed field at the address reached after the final step. With no offsets, read the field at the module-relative root itself. Confirm the traversal order against a live observation. Cheat Engine's edit dialog can display the chain in a different visual order.

## 4. Record the exact build and a layout guard

Record the running executable's basename, exact Windows file version, and SHA-256 fingerprint. Record the loaded root module's basename and path. If you wrote down an absolute module root, record its module base from the same session and subtract it to obtain the root offset. Cheat Engine's **Enumerate DLLs and Symbols** view lists loaded modules. [Cheat Engine module list](https://wiki.cheatengine.org/index.php?title=Help_File%3AMenus_and_Features).

In GameSeer's editor, use **Browse…** next to **Executable name** to select the exact executable and capture its file version and fingerprint. You can also record the same values in PowerShell. [Microsoft file hashing documentation](https://learn.microsoft.com/en-us/powershell/module/microsoft.powershell.utility/get-filehash).

```powershell
$exe = Get-Item -LiteralPath '.\path\to\tested-executable.exe'
$exe.Name
$exe.VersionInfo.FileVersion
(Get-FileHash -LiteralPath $exe.FullName -Algorithm SHA256).Hash
```

A module-based profile needs an independently verified layout guard. Use a stable, documented layout marker and record its module-relative address and exact unsigned 64-bit value. For example, use a version field in a target you own and can corroborate with its build documentation. Confirm it in each fresh launch and after relevant state changes. A changing gameplay value is unsuitable for a layout guard. If a reliable guard is unavailable, retain the research notes until you can validate one. The fixture provider checks the published layout marker itself. [Layout guard and schema details](profile-authoring.md#specify-and-guard-an-address).

## 5. Save, preview, and verify

If your Cheat Engine table already has a supported module-relative entry, choose **Import Cheat Engine table** to fill in its address and type. Review the imported row, capture the executable build, and supply the verified guard. Continue below with a draft you can preview. [Table import steps](profile-authoring.md#import-a-cheat-engine-table).

1. In GameSeer, choose **New profile**. Use **Edit profile** for an existing user profile or **Copy profile** to make an editable copy of a bundled one. Choose a unique profile ID for a new profile or copy.
2. Fill in the executable identity and guard. Add one cheat. Choose **Set** and the observed type, enter a modest default value, and supply the module, root offset, and ordered pointer offsets. Leave the optional shortcut blank during research. For the fixture exercise, choose **Use the bundled fixture address provider** and enter the single gold offset `20`.
3. Leave **I verified this cheat on fresh launches** unchecked and select **Save profile**. Select the profile and running PID, click **Attach**, then click **Preview** on the cheat or **Preview all** to read every inactive row. Compare the reading with the target, change the value using normal controls, and preview again. Repeat on at least two fresh process launches.
4. Once the readings match, detach, select **Edit profile**, check **I verified this cheat on fresh launches**, and save. Reattach and preview the row again. A successful preview is required for writes on every attachment, even when the row is marked **Author verified**.
5. Confirm the live reading and select **Apply** once. Observe the intended change and check a related field for unintended effects. Repeat on a fresh launch and record both results. Add a unique shortcut or a freeze after the one-time action is verified.

JSON profiles support the same workflow. **Import** adds a profile from JSON and **Export** saves the selected profile. Use the [profile template](../examples/game-profile.template.json) and the [cheat definition template](../examples/cheat-definition.template.json). Replace the placeholders before importing. The editor accepts decimal and hexadecimal address inputs such as `0x14` and signed pointer offsets such as `-0x8`. JSON stores offsets and guard values as decimal numbers, and the cheat's configured `value` as a string. A draft has `"verified": false`. An omitted flag also leaves the cheat in preview-only mode. [GameSeer v1 profile schema](../../schemas/game-profile-v1.schema.json).

The following object belongs inside the `cheats` array of a profile for `Trainer.TestTarget.exe`. It represents the gold field explored above. Give your draft profile a unique ID to keep it separate from the bundled profile. [Complete fixture profile](../../profiles/controlled-target.json).

```json
{
  "id": "recorded-gold",
  "name": "Set gold",
  "description": "Set the fixture gold counter once.",
  "kind": "set",
  "valueType": "int32",
  "value": "30",
  "address": { "provider": "fixture", "offsets": [20] },
  "verified": false
}
```

## Troubleshoot and update

| What you see | What to check |
| --- | --- |
| Target is missing | Confirm the PID and actual game executable name. Some launchers start a separate process. |
| Attachment rejects the build | Compare the running executable's exact version and SHA-256 with the profile's allowlists. |
| Layout guard mismatch | Confirm the guard's module, traversal, and full unsigned value in this exact build. |
| Module missing or root outside the module | Check the loaded module's basename, whether gameplay has loaded it, and whether you entered a module-relative offset. |
| Null pointer or failed read | Play to a state where the value exists. Recheck traversal order, signed offsets, and whether the addresses still resolve after a restart. |
| The resolved address changed | Preview the row again. The action or freeze stopped when the address differed from the preview. |
| Preview differs from the target | Recheck the type and signedness, field identity, and how the UI rounds or caches values. Keep the row unverified until it agrees. |
| **Apply** is disabled | Check the row's verification marker and complete a successful individual or batch preview after attaching. |

After a game update, select the old profile and the new running process, then choose **Check game update** while detached. Record the observed identity and compare the guard and address results with your earlier evidence. Use **Create update draft** to prepare a profile for the new build and repeat your read-only verification across fresh launches. Treat a matching version string with a different fingerprint as a distinct build. [Profile compatibility and updates](profile-authoring.md#validate-after-a-target-update).
