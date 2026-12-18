# Implementation roadmap

Mark tasks complete when the code, documentation, and available checks support them. Track blocked verification and the latest commands in [PROGRESS.md](PROGRESS.md).

## Phase 0 · Environment and project initialization

- [x] Inspect Git, working tree, operating systems, SDKs, and native test availability.
- [x] Initialize the solution, application layers, project references, and test projects.
- [x] Enable nullable reference types, compiler warnings, analyzers, and formatting rules.
- [x] Add Git ignore rules and persistent project documentation.
- [x] Restore, build, and execute initial tests where supported.
- [x] Review and commit the foundation in scoped changes.

**Acceptance** · The solution builds with coherent dependencies, available tests execute successfully, and architecture and development practices are recorded.

## Phase 1 · Process detection and management

- [x] Define testable process discovery and session contracts.
- [x] Find eligible Windows processes by executable name and PID.
- [x] Establish and detach sessions tied to a specific process instance.
- [x] Detect process termination, reject stale sessions, and handle permission failures.
- [x] Apply disposable native handle ownership and structured diagnostics.
- [x] Execute portable lifecycle and native Windows discovery, lifetime, and cleanup tests.

**Acceptance** · Discover the running controlled process, establish and terminate a session safely, and verify resource release and exit handling in relevant tests.

## Phase 2 · Memory access engine

- [x] Define the memory service and implement scoped Win32 access.
- [x] Implement 64-bit addresses and typed primitive reads and writes.
- [x] Resolve module bases and pointer chains with checked arithmetic.
- [x] Handle invalid addresses, partial operations, and process exit.
- [x] Minimize process access rights and test cleanup and failure behavior.
- [x] Build a controlled target with changing health, maximum health, stamina, gold, ammunition, and experience.
- [x] Document the target's test-only layout mechanism and add native integration tests.

**Acceptance** · Read and modify the controlled target, validate pointer resolution and supported primitives, and verify that invalid operations and operations after process exit fail safely.

The Windows tests exercised the fixture and all ten supported primitive types.

## Phase 3 · Modular cheat engine

- [x] Define cheat, activation result, error, state, cancellation, and game session contracts.
- [x] Implement one-time set and increment actions with configurable values.
- [x] Implement cancellable value freezes with configurable intervals.
- [x] Support toggle, deactivation, and emergency disable-all.
- [x] Prevent duplicate execution loops, synchronize lifecycle transitions, and propagate failures.
- [x] End active execution on process exit.
- [x] Execute the native controlled-target cheat test.

**Acceptance** · Freeze health, set gold, increment experience, toggle persistent actions, and verify exit cancellation and emergency disable-all without duplicate loops.

## Phase 4 · Game profiles and configuration

- [x] Define a versioned JSON profile format and schema.
- [x] Implement discovery, parsing, validation, import, and export.
- [x] Model executable identity, compatibility metadata, cheat IDs and descriptions, value types, pointer chains, and hotkeys.
- [x] Reject malformed or unsupported input, duplicate IDs, and conflicting keybindings.
- [x] Add a functional controlled-target profile, an authoring example, and validation tests.

**Acceptance** · Load valid profiles dynamically, report clear errors for invalid ones, and use configured common cheats on the controlled target without core changes.

Portable tests validate the bundled profile and the native fixture test uses its cheat definitions.

## Phase 5 · Global hotkeys

- [x] Define registration and lifecycle contracts.
- [x] Implement Windows global registration and release with modifier and function key support.
- [x] Handle registration conflicts and suppress repeated activation from held keys.
- [x] Activate cheats through configurable session-scoped shortcuts.
- [x] Support emergency disable-all and focus safeguards.
- [x] Test lifecycle behavior.
- [x] Execute native registration tests and verify key delivery with the controlled target focused.
- [ ] Verify held-key behavior with a physical keyboard.

**Acceptance** · Support configurable, focused controlled-target hotkeys, clearly surface conflicts, and release every registration on session end or shutdown.

## Phase 6 · WPF desktop application

- [x] Build the original dark WPF shell and MVVM presentation layer.
- [x] Build a searchable library with profile import, local artwork, and compatibility information.
- [x] Build game details with process status, attachment, available actions, configurable values, and hotkey editing.
- [x] Build settings for hotkeys, notifications, sounds, profile directory, and tray behavior.
- [x] Build diagnostics for active session, logs, profile errors, and compatibility warnings.
- [x] Synchronize hotkey and UI state with the engine, marshal UI updates correctly, and complete shutdown cleanup.
- [x] Verify packaged startup, interactive controls, and the controlled-target workflow on Windows.

**Acceptance** · Launch the app, select the controlled target, observe detection, and activate actions from a responsive and synchronized interface with clear feedback.

## Phase 7 · Compatibility and extensibility

- [x] Validate executable version and optional fingerprint before activation.
- [x] Validate expected memory layouts before modifications and report incompatible targets.
- [x] Evaluate byte-pattern resolution for verified offline targets where justified.
- [x] Provide game-specific extension points, a game support template, and profile authoring guidance.
- [x] Document controlled research, restart verification, and validation after target updates.
- [x] Test incompatible builds and failed layout checks with portable tests.
- [x] Execute the controlled-target workflow on Windows.

**Acceptance** · Add declarative support without core changes, explain the code extension mechanism, reject incompatible versions, and keep the controlled target functional.

## Phase 8 · Quality, reliability, and usability

- [x] Add configurable activation and deactivation sounds.
- [x] Add system tray and minimize-to-tray behavior.
- [x] Persist settings and hotkey customizations locally.
- [x] Manage the profile directory and improve diagnostics and errors.
- [x] Review concurrency, cancellation, resource disposal, memory permissions, profile validation, and performance.
- [x] Add tests for discovered gaps, review the code, and address defects.
- [x] Verify preference persistence, repeated attachment and detachment, process exit cleanup, and minimize-to-tray.
- [ ] Verify tray menu restore and exit interactively.

**Acceptance** · Repeated attachment and detachment are reliable, persistent actions stop, shutdown releases resources, settings survive launch, and malformed profiles produce recoverable errors.

## Phase 9 · CI and distribution

- [x] Add a Windows GitHub Actions restore, build, test, formatting, and static analysis workflow with scoped permissions.
- [x] Generate Windows x64 release artifacts reproducibly.
- [x] Evaluate self-contained and single-file publishing.
- [x] Produce a portable distribution or installer and document installation and updates.
- [x] Document versioning and update the changelog. Verify the published ZIP contents.
- [x] Launch and exercise the framework-dependent and self-contained Windows packages.
- [x] Observe the hosted CI run.

**Acceptance** · The repository has a functional Windows CI definition, the release commands can generate a distributable app on Windows, and remaining packaging limitations are recorded.

## Phase 10 · Integration and handoff

- [x] Review architecture, dependencies, public interfaces, outstanding TODOs, documents, and Git history.
- [x] Run the full available portable automated suite.
- [x] Execute native controlled-target integration tests.
- [x] Verify the end-to-end desktop workflow and published application.
- [x] Review new profile authoring and resolve defects found during the review.
- [x] Record unresolved limitations and the next enhancement priorities.

**Acceptance** · Launch the two applications, select and attach the controlled target, trigger actions through the UI and a global hotkey, modify a value, toggle a freeze, edit a keybinding, disable all actions, and verify cleanup on target and trainer exit. Record the evidence for each available check and identify remaining manual verification.

## Phase 11 · Consistent Windows CI checkouts

- [x] Reproduce the hosted formatting diagnostics from a clean CRLF checkout.
- [x] Enforce LF for tracked text and verify that renormalization changes zero existing files.
- [x] Verify formatting, Release build, tests, and both Windows ZIP variants with the original quality gates.
- [x] Observe a hosted run of the correction after an authorized push.

## Phase 12 · Reliability

- [x] Release pending game hotkeys immediately when the session ends.
- [x] Recheck cancellation before writing after address resolution and start session cleanup during shutdown.
- [x] Verify suppression of repeated key-down events and activation after release on Windows.
- [ ] Verify repeat suppression with a physical keyboard.
- [x] Verify restore and exit through the real GameSeer menu after a simulated tray notification.
- [ ] Verify clicking the icon from the Explorer notification area interactively.

## Phase 13 · Profile authoring

- [x] Create and edit user profiles and their actions in the WPF application.
- [x] Capture executable identity, parse typed addresses and offsets, and preserve JSON import/export.
- [x] Preview typed reads and require the verified flag and a matching previewed address for writes.
- [x] Validate new features with portable tests and the owned Windows fixture.

## Phase 14 · Research documentation

- [x] Document read-only value and pointer research, executable identity, and the first profile workflow.
- [x] Provide profile and cheat templates, a worksheet, and troubleshooting and update steps.

## Phase 15 · Profile workflow

1. [x] Import supported numeric `.CT` entries into the profile editor as unverified drafts and report skipped entries.
2. [x] Check the exact running build, layout guard, and stored cheat values with read-only process access. Offer a separate update draft.
3. [x] Add **Preview all** for the attached session with per-cheat readings and a batch summary.
4. [x] Update the existing authoring and first-cheat research guides.
5. [x] Verify the complete workflow on the controlled Windows target and record the results.

**Acceptance** · Table imports and update drafts use validated profile storage. Preview all leaves target values unchanged, skips active freezes, and enables writes only for successfully previewed author-verified cheats in the current session.
