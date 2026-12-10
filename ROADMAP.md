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
- [ ] Execute the Windows discovery, lifetime, and cleanup tests. Portable lifecycle tests passed.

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

Native execution remains blocked by Windows Application Control.

## Phase 3 · Modular cheat engine

- [x] Define cheat, activation result, error, state, cancellation, and game session contracts.
- [x] Implement one-time set and increment actions with configurable values.
- [x] Implement cancellable value freezes with configurable intervals.
- [x] Support toggle, deactivation, and emergency disable-all.
- [x] Prevent duplicate execution loops, synchronize lifecycle transitions, and propagate failures.
- [x] End active execution on process exit.
- [ ] Execute the native controlled-target cheat test.

**Acceptance** · Freeze health, set gold, increment experience, toggle persistent actions, and verify exit cancellation and emergency disable-all without duplicate loops.

## Phase 4 · Game profiles and configuration

- [ ] Define a versioned JSON profile format and schema.
- [ ] Implement discovery, parsing, validation, import, and export.
- [ ] Model executable identity, compatibility metadata, cheat IDs and descriptions, value types, pointer chains, and hotkeys.
- [ ] Reject malformed or unsupported input, duplicate IDs, and conflicting keybindings.
- [ ] Add a functional controlled-target profile, an authoring example, and validation tests.

**Acceptance** · Load valid profiles dynamically, report clear errors for invalid ones, and use configured common cheats on the controlled target without core changes.

## Phase 5 · Global hotkeys

- [ ] Define registration and lifecycle contracts.
- [ ] Implement Windows global registration and release with modifier and function key support.
- [ ] Handle registration conflicts and suppress repeated activation from held keys.
- [ ] Activate cheats through configurable session-scoped shortcuts.
- [ ] Support emergency disable-all and focus safeguards.
- [ ] Test lifecycle behavior and verify key delivery with the controlled target focused.

**Acceptance** · Support configurable, focused controlled-target hotkeys, clearly surface conflicts, and release every registration on session end or shutdown.

## Phase 6 · WPF desktop application

- [ ] Build the original dark WPF shell and MVVM presentation layer.
- [ ] Build a searchable library with profile import, local artwork, and compatibility information.
- [ ] Build game details with process status, attachment, available actions, configurable values, and hotkey editing.
- [ ] Build settings for hotkeys, notifications, sounds, profile directory, and tray behavior.
- [ ] Build diagnostics for active session, logs, profile errors, and compatibility warnings.
- [ ] Synchronize hotkey and UI state with the engine, marshal UI updates correctly, and complete shutdown cleanup.
- [ ] Verify startup, responsiveness, and the controlled-target workflow on Windows.

**Acceptance** · Launch the app, select the controlled target, observe detection, and activate actions from a responsive and synchronized interface with clear feedback.

## Phase 7 · Compatibility and extensibility

- [ ] Validate executable version and optional fingerprint before activation.
- [ ] Validate expected memory layouts before modifications and report incompatible targets.
- [ ] Evaluate byte-pattern resolution for verified offline targets where justified.
- [ ] Provide game-specific extension points, a game support template, and profile authoring guidance.
- [ ] Document controlled research, restart verification, and validation after target updates.
- [ ] Test incompatibility handling and the unchanged controlled-target workflow.

**Acceptance** · Add declarative support without core changes, explain the code extension mechanism, reject incompatible versions, and keep the controlled target functional.

## Phase 8 · Quality, reliability, and usability

- [ ] Add configurable activation and deactivation sounds.
- [ ] Add system tray and minimize-to-tray behavior.
- [ ] Persist settings and hotkey customizations locally.
- [ ] Manage the profile directory and improve diagnostics and errors.
- [ ] Review concurrency, cancellation, resource disposal, memory permissions, profile validation, and performance.
- [ ] Add tests for discovered gaps, review the code, and address defects.

**Acceptance** · Repeated attachment and detachment are reliable, persistent actions stop, shutdown releases resources, settings survive launch, and malformed profiles produce recoverable errors.

## Phase 9 · CI and distribution

- [ ] Add a Windows GitHub Actions restore, build, test, formatting, and static analysis workflow with scoped permissions.
- [ ] Generate Windows x64 release artifacts reproducibly.
- [ ] Evaluate self-contained and single-file publishing.
- [ ] Produce a portable distribution or installer and document installation and updates.
- [ ] Document versioning, update the changelog, and verify packaged execution where possible.

**Acceptance** · The repository has a functional Windows CI definition, the release commands can generate a distributable app on Windows, and remaining packaging limitations are recorded.

## Phase 10 · Integration and handoff

- [ ] Review architecture, dependencies, public interfaces, outstanding TODOs, documents, and Git history.
- [ ] Run the full available automated suite and controlled-target integration tests.
- [ ] Verify the end-to-end desktop workflow and published application.
- [ ] Review new profile authoring, remove obsolete experiments, and resolve discovered defects.
- [ ] Record unresolved limitations and the next enhancement priorities.

**Acceptance** · Launch the two applications, select and attach the controlled target, trigger actions through the UI and a global hotkey, modify a value, toggle a freeze, edit a keybinding, disable all actions, and verify cleanup on target and trainer exit. Record the evidence for each available check and identify remaining manual verification.
