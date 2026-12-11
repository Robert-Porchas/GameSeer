# GameSeer for Windows x64

Extract the full portable ZIP into a folder you can write to. Open `GameSeer/GameSeer.exe`. The framework-dependent package requires the x64 .NET 10 Desktop Runtime. The self-contained package includes the runtime for both programs. [Microsoft .NET 10 download](https://dotnet.microsoft.com/download/dotnet/10.0).

## Try the controlled target

1. Open `TestTarget/Trainer.TestTarget.exe`.
2. Select **GameSeer Test Target** in GameSeer and attach to the running instance.
3. Select **Preview** in the **Set gold** row, then select **Apply** and watch the fixture update.
4. Disable active cheats, then close the fixture and GameSeer.

[Controlled target details](controlled-target.md).

## Build a portable ZIP

Run from the source repository on Windows with the .NET 10 SDK and PowerShell.

```powershell
./scripts/publish-windows.ps1
./scripts/publish-windows.ps1 -SelfContained
```

The script uses `dotnet publish` in Release for `win-x64`, with the trainer and fixture in separate directories. It uses the trainer project version in the ZIP filename and writes to `artifacts/` by default. It checks the executables, bundled profile, and fixture file version before saving the archive.

The default ZIP uses the installed desktop runtime and takes less disk space. The self-contained ZIP is larger and needs a rebuild to pick up runtime patches. Both are multi-file deployments. This preserves explicit WPF runtime assets and keeps game profiles next to the trainer for easy inspection. Keep the extracted files together. [Microsoft .NET deployment modes](https://learn.microsoft.com/dotnet/core/deploying/).

## Update and remove

Close GameSeer and extract the new ZIP into a fresh directory. Launch the new executable to reuse your saved preferences, keybindings, and user profiles. These are managed separately from the application files under your Windows user account, with an optional custom profile directory. Delete the retired application directory when you are ready to remove that version.

## Versioning and distribution status

The trainer uses semantic versions in `Trainer.Desktop.csproj`. Profile schema and controlled-target file versions evolve independently. See `CHANGELOG.md` for release changes. The distribution is a portable ZIP without an installer or automatic updates. Local builds are unsigned, and a Windows application-control policy may require authorization before they can run.

The Windows workflow restores, builds, checks formatting, runs native tests, and produces a ZIP. A manually dispatched run can retain that ZIP as a workflow artifact when the upload option is selected.
