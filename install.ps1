# Unity Expert for Codex by Fitznt. Run from the Unity project root.
# https://github.com/Fitznt/unity-expert-codex
[CmdletBinding()]
param(
    # Optional local copy of the exact Windows release. The same hash is enforced.
    [string] $ArchivePath
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$version = '0.3.1'
$archiveName = "unity-expert-$version-windows-x64.zip"
$release = "https://github.com/Fitznt/unity-expert-codex/releases/download/v$version/$archiveName"
$sha256 = '657caf50b39df3c6bef271279bf0391c8644ce927fcfc5fdca3b5f4fa14a2be8'

if ($env:OS -ne 'Windows_NT' -or -not [Environment]::Is64BitOperatingSystem -or
    ($env:PROCESSOR_ARCHITECTURE -ne 'AMD64' -and $env:PROCESSOR_ARCHITEW6432 -ne 'AMD64')) {
    throw 'This installer requires Windows x64. See the README for manual installation.'
}

$location = Get-Location
$project = $location.ProviderPath
if ($location.Provider.Name -ne 'FileSystem' -or
    -not [IO.Directory]::Exists((Join-Path $project 'Assets')) -or
    -not [IO.File]::Exists((Join-Path $project 'ProjectSettings/ProjectVersion.txt')) -or
    -not [IO.File]::Exists((Join-Path $project 'Packages/manifest.json'))) {
    throw 'Run this command in the Unity project root containing Assets, Packages and ProjectSettings.'
}

$agents = Join-Path $project '.agents'
$skills = Join-Path $agents 'skills'
$target = Join-Path $skills 'unity-expert'
foreach ($path in @($agents, $skills, $target)) {
    if (Test-Path -LiteralPath $path) {
        $item = Get-Item -LiteralPath $path -Force
        if (-not $item.PSIsContainer -or ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
            throw "Expected a regular directory at $path. Nothing was installed."
        }
    }
}
if ([IO.Directory]::Exists($target)) {
    if (-not [IO.File]::Exists((Join-Path $target 'SKILL.md'))) {
        throw "The folder $target exists without SKILL.md. Check it manually. Nothing was overwritten."
    }
    Write-Output "Existing skill left unchanged at $target. For an update, back it up and move it outside .agents/skills first."
    return
}

# Stage on the same volume so the final rename never merges two skill directories.
$workName = '.unity-expert-install-' + [guid]::NewGuid().ToString('N')
$work = Join-Path $project $workName
$null = New-Item -ItemType Directory -Path $work
try {
    $zip = Join-Path $work $archiveName
    if ($ArchivePath) {
        Copy-Item -LiteralPath $ArchivePath -Destination $zip
    } else {
        # Windows PowerShell treats brackets in -OutFile as wildcard syntax.
        $download = Invoke-WebRequest -UseBasicParsing -Uri $release -TimeoutSec 120
        [IO.File]::WriteAllBytes($zip, $download.RawContentStream.ToArray())
    }
    if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $sha256) {
        throw "SHA-256 mismatch for $archiveName. Nothing was installed."
    }

    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $unpacked = Join-Path $work 'unpacked'
    [IO.Compression.ZipFile]::ExtractToDirectory($zip, $unpacked)
    $source = Join-Path $unpacked 'unity-expert'
    foreach ($required in 'SKILL.md', 'LICENSE', 'bin/unity-expert.exe', 'bin/THIRD-PARTY-NOTICES.txt') {
        if (-not [IO.File]::Exists((Join-Path $source $required))) {
            throw "Missing $required in $archiveName."
        }
    }
    $null = [IO.Directory]::CreateDirectory($skills)
    [IO.Directory]::Move($source, $target)
} finally {
    $stage = Get-Item -LiteralPath $work -Force
    if ($stage.FullName -eq $work -and $stage.Parent.FullName -eq $project -and
        $stage.Name -eq $workName -and -not ($stage.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $stage.FullName -Recurse -Force
    }
}
Write-Output "Installed Unity Expert $version at $target."
Write-Output 'Open this project in a new Codex chat and try $unity-expert.'
