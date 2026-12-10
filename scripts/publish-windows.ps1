[CmdletBinding()]
param(
    [switch]$SelfContained,
    [string]$OutputDirectory,
    [string]$DotnetPath = 'dotnet'
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

if ([System.Environment]::OSVersion.Platform -ne [System.PlatformID]::Win32NT) {
    throw 'Run publishing from PowerShell on Windows with the .NET 10 SDK.'
}

function Publish-Project {
    param([string]$Project, [string]$Destination)

    & $DotnetPath publish $Project --configuration Release --runtime win-x64 `
        --self-contained $runtimeIncluded --output $Destination `
        -p:PublishSingleFile=false -p:DebugType=None -p:DebugSymbols=false
    if ($LASTEXITCODE -ne 0) {
        throw "Publishing '$Project' failed with exit code $LASTEXITCODE."
    }
}

$repository = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutputDirectory)) {
    $OutputDirectory = Join-Path $repository 'artifacts'
}

$outputPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
$workspace = Join-Path ([System.IO.Path]::GetTempPath()) ('gameseer-publish-' + [System.Guid]::NewGuid().ToString('N'))
$archiveTemporaryPath = $null
$runtimeIncluded = $SelfContained.IsPresent.ToString().ToLowerInvariant()
$deployment = if ($SelfContained) { 'self-contained' } else { 'framework-dependent' }

Push-Location -LiteralPath $repository
try {
    $desktopProject = 'src/Trainer.Desktop/Trainer.Desktop.csproj'
    $fixtureProject = 'tests/Trainer.TestTarget/Trainer.TestTarget.csproj'
    $version = & $DotnetPath msbuild $desktopProject -nologo -p:Configuration=Release -getProperty:Version |
        Select-Object -Last 1
    if ($LASTEXITCODE -ne 0 -or $version -notmatch '^[0-9]+\.[0-9]+\.[0-9]+(?:[-+][0-9A-Za-z.+-]+)?$') {
        throw 'Could not read a package version from Trainer.Desktop.csproj.'
    }

    $desktop = Join-Path $workspace 'GameSeer'
    $fixture = Join-Path $workspace 'TestTarget'
    Publish-Project -Project $desktopProject -Destination $desktop
    Publish-Project -Project $fixtureProject -Destination $fixture

    $applicationExe = Join-Path $desktop 'GameSeer.exe'
    $fixtureExe = Join-Path $fixture 'Trainer.TestTarget.exe'
    $fixtureProfile = Join-Path $desktop 'profiles/controlled-target.json'
    foreach ($file in @($applicationExe, $fixtureExe, $fixtureProfile)) {
        if (-not [System.IO.File]::Exists($file) -or (Get-Item -LiteralPath $file).Length -eq 0) {
            throw "Publish output is missing or empty. Expected '$file'."
        }
    }

    $profile = Get-Content -LiteralPath $fixtureProfile -Raw -Encoding UTF8 | ConvertFrom-Json
    $fixtureVersion = [System.Diagnostics.FileVersionInfo]::GetVersionInfo($fixtureExe).FileVersion
    if ($profile.compatibility.fileVersions -cnotcontains $fixtureVersion) {
        throw "The packaged test target file version '$fixtureVersion' is outside the bundled profile's allowlist."
    }

    Copy-Item -LiteralPath 'docs/guides/distribution.md' -Destination (Join-Path $workspace 'README.md')
    Copy-Item -LiteralPath 'docs/guides/controlled-target.md', 'CHANGELOG.md' -Destination $workspace

    [void][System.IO.Directory]::CreateDirectory($outputPath)
    $archivePath = Join-Path $outputPath "GameSeer-$version-win-x64-$deployment.zip"
    $archiveTemporaryPath = Join-Path $outputPath ('.gameseer-' + [System.Guid]::NewGuid().ToString('N') + '.tmp')

    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $archive = [System.IO.Compression.ZipFile]::Open($archiveTemporaryPath, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        $files = [System.IO.Directory]::GetFiles($workspace, '*', [System.IO.SearchOption]::AllDirectories)
        [System.Array]::Sort($files, [System.StringComparer]::Ordinal)
        $timestamp = [System.DateTimeOffset]::new(1980, 1, 1, 0, 0, 0, [System.TimeSpan]::Zero)
        foreach ($file in $files) {
            $entryName = $file.Substring($workspace.Length + 1).Replace('\', '/')
            $entry = $archive.CreateEntry($entryName, [System.IO.Compression.CompressionLevel]::Optimal)
            $entry.LastWriteTime = $timestamp
            $source = [System.IO.File]::OpenRead($file)
            try {
                $entryStream = $entry.Open()
                try {
                    $source.CopyTo($entryStream)
                }
                finally {
                    $entryStream.Dispose()
                }
            }
            finally {
                $source.Dispose()
            }
        }
    }
    finally {
        $archive.Dispose()
    }

    if ([System.IO.File]::Exists($archivePath)) {
        [System.IO.File]::Replace($archiveTemporaryPath, $archivePath, [NullString]::Value)
    }
    else {
        [System.IO.File]::Move($archiveTemporaryPath, $archivePath)
    }

    Write-Output $archivePath
}
finally {
    Pop-Location
    if ($archiveTemporaryPath -and [System.IO.File]::Exists($archiveTemporaryPath)) {
        [System.IO.File]::Delete($archiveTemporaryPath)
    }

    if ([System.IO.Directory]::Exists($workspace)) {
        [System.IO.Directory]::Delete($workspace, $true)
    }
}
