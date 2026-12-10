# Windows verification

Run on Windows x64 with authorization to build and execute the repository binaries. Use the packaged trainer and owned fixture to verify the installed workflow.

## Automated checks

```powershell
dotnet restore PersonalTrainer.sln
dotnet build PersonalTrainer.sln -c Release --no-restore
dotnet format PersonalTrainer.sln --no-restore --verify-no-changes
dotnet test PersonalTrainer.sln -c Release --no-build -- RunConfiguration.TreatNoTestsAsError=true
```

Check that the Win32 and fixture tests were discovered and executed. On Linux, the Windows-only tests report explicit skips.

## Desktop workflow

1. Extract the ZIP. Launch `GameSeer/GameSeer.exe` and `TestTarget/Trainer.TestTarget.exe`. Confirm the library shows **GameSeer Test Target** and detects its PID.
2. Select that PID and attach. Check that the game reports version `1.0.0.0` and a validated layout.
3. Turn off **Auto-step** in the fixture. Change the gold value field in GameSeer to `321` and apply it. Verify the fixture shows gold `321`.
4. Bring the fixture to the foreground and press `Ctrl+F3`. Check the configured experience increment and that holding the keys produces a single action.
5. Toggle the health freeze on in GameSeer, step the fixture, and confirm health returns to the configured value. Toggle the freeze off with `Ctrl+F1` while the fixture is focused. Step it again and confirm health decreases.
6. Change the gold shortcut to `Ctrl+F6` and save. With the fixture focused, confirm `Ctrl+F6` activates the action. Check that a duplicate profile shortcut produces a clear conflict and preserves the current shortcut.
7. Enable a freeze and use `Ctrl+Shift+F11` with another window focused. Confirm the switch clears and the target value can change again.
8. Close the fixture during a freeze. Confirm GameSeer reports process exit, disables cheat controls, and releases game shortcuts. Restart the fixture, attach again, and repeat a one-time action.
9. In Settings, enable minimize-to-tray and save. Minimize GameSeer, restore it from the tray, then exit from the tray. Confirm the process and its tray icon are gone.
10. Reopen GameSeer and confirm the edited shortcut and tray preference persisted. Repeat the attach and detach sequence to check that registrations can be reacquired.

Record Windows version, app and fixture build versions, test counts, and observations in [PROGRESS.md](../../PROGRESS.md).
