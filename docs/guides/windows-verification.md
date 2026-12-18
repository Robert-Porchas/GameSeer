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
3. Turn off **Auto-step** in the fixture. Select **Preview all** and check that all four rows succeed and the displayed gold is unchanged. Change the gold value field in GameSeer to `321` and apply it. Verify the fixture shows gold `321`.
4. Select **Preview** for **Add experience**. Bring the fixture to the foreground and press `Ctrl+F3`. Check one configured experience increment.
5. Select **Preview** for **Freeze health**, then toggle the freeze on in GameSeer, step the fixture, and confirm health returns to the configured value. Toggle the freeze off with `Ctrl+F1` while the fixture is focused. Step it again and confirm health decreases.
6. Change the gold shortcut to `Ctrl+F6` and save. With the fixture focused, confirm `Ctrl+F6` activates the action. Check that a duplicate profile shortcut produces a clear conflict and preserves the current shortcut.
7. Enable a freeze and use `Ctrl+Shift+F11` with another window focused. Confirm the switch clears and the target value can change again.
8. Close the fixture during a freeze. Confirm GameSeer reports process exit, disables cheat controls, and releases game shortcuts. Restart the fixture, attach again, preview the row, and repeat a one-time action.
9. Use the tray menu procedure below to check restoration and shutdown.
10. Reopen GameSeer and confirm the edited shortcut and tray preference persisted. Repeat the attach and detach sequence to check that registrations can be reacquired.

## Physical held-key procedure

1. Start a fresh fixture and disable **Auto-step**. Select **Reset** and confirm **Experience** is `1000`.
2. Attach in GameSeer. Confirm **Add experience** is configured for `500` and `Ctrl+F3`, then select **Preview**.
3. Bring the fixture to the foreground. Hold `Ctrl`, press and hold `F3` for three seconds, and check that experience reaches `1500` and stays there.
4. Release both keys. Press `Ctrl+F3` once more. Experience should reach `2000`.

## System tray menu procedure

1. In **Settings**, enable **Minimize to the system tray** and select **Save settings**. Attach to the fixture, turn off its **Auto-step**, preview **Freeze health**, and enable it at `100`.
2. Minimize GameSeer. Confirm its main window disappears while the trainer process stays running. Click **Show hidden icons** in the Windows notification area if necessary.
3. Right-click the GameSeer icon and select **Open GameSeer**. Confirm that the same attached session and active freeze are visible.
4. Minimize again and use **Exit GameSeer** from the same menu. Confirm its process and tray icon disappear. Keep the fixture open, click **Step**, and confirm health remains at `96` after waiting at least one second.

Record Windows version, app and fixture build versions, test counts, and observations in [PROGRESS.md](../../PROGRESS.md).
