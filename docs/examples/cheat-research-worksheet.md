# Cheat research worksheet

Copy this worksheet for one value and one target build. Keep your project notes with the observed source, and keep save files and game executables local. [Research walkthrough](../guides/cheat-research.md).

## Target build

| Field | Observation |
| --- | --- |
| Game and offline mode | |
| Executable basename and local path | |
| Windows file version | |
| Executable SHA-256 | |
| Platform and architecture | |
| Test save or scenario | |
| Research date | |

## Value discovery

| Field | Observation |
| --- | --- |
| Visible value and where it appears | |
| Normal action that changes it | |
| Cheat Engine scan type and value type | |
| GameSeer data type and evidence for width and signedness | |
| Expected effect of the cheat | |
| Nearby or related fields to check | |

| Launch or state | PID | Target field address | Visible value before and after | Observed memory value before and after |
| --- | --- | --- | --- | --- |
| Initial launch | | | | |
| Fresh launch 1 | | | | |
| Fresh launch 2 | | | | |
| Relevant reload or state change | | | | |

## Persistent path and layout guard

| Field | Observation |
| --- | --- |
| Loaded module basename and local path | |
| Module base and root address from the same launch | |
| Root offset as a decimal integer | |
| Signed pointer offsets in traversal order as decimal integers | |
| Fixture descriptor and layout version, if applicable | |
| Guard module and root offset | |
| Guard offsets in traversal order | |
| Exact unsigned 64-bit guard value as a decimal integer | |
| Source that identifies the guard and observations that show it is stable | |

## Profile and verification

| Field | Observation |
| --- | --- |
| Profile ID and cheat ID | |
| Action and configured value | |
| Freeze interval or optional shortcut | |
| Preview reading and matching in-game value on fresh launch 1 | |
| Preview reading and matching in-game value on fresh launch 2 | |
| One-time write, visible result, and related-field check | |
| Result after repeating the write on a fresh launch | |
| Status and last verified build | |

Before marking the row verified, confirm that the recorded path, type, and guard match every observed launch. Preview again after each attachment. Start a new worksheet for a changed executable build or layout.
