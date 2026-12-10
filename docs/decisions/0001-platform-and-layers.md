# ADR 0001 · Windows desktop with a portable core

**Status** Accepted.

## Context

GameSeer needs a Windows desktop interface, native process and hotkey access, and a reusable engine suitable for automated tests on other hosts. The app is local-first. The initial repository contains no existing product code or framework constraints.

## Decision

Use C# on .NET 10 and WPF on Windows x64, with MVVM for presentation. Use documented Win32 APIs through P/Invoke within a dedicated Windows adapter. Place session, cheat, and configuration contracts in a portable library and game-specific code in a separate project. Use a repository-owned executable to exercise native integration. Keep distribution and persistent configuration local.

## Alternatives considered

- A single WPF project is simpler to start and makes portable testing and keeping native lifecycle decisions out of UI code harder.
- A cross-platform desktop framework adds a UI dependency while the supported native integrations remain Windows-specific.
- A browser frontend requires a local host or bridge for native capabilities and adds an application boundary unrelated to the requested offline workflow.

## Consequences

Portable tests can run wherever .NET 10 is available. WPF and Win32 behavior require Windows for execution. The initial support contract is Windows x64 and tested target layouts. Platform abstractions represent needed process, memory, and hotkey behavior and can stay narrow as the implementation grows.
