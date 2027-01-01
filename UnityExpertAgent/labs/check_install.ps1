# Run in PowerShell on Windows x64 with the release ZIP as the only argument.
param([Parameter(Mandatory)][string] $ArchivePath)
$ErrorActionPreference = 'Stop'
$archive = (Resolve-Path -LiteralPath $ArchivePath).ProviderPath
$installer = Join-Path $PSScriptRoot '../../install.ps1'
$temp = [IO.Path]::GetFullPath([IO.Path]::GetTempPath())
$name = 'Unity Expert [test] ' + [guid]::NewGuid().ToString('N')
$project = Join-Path $temp $name
$target = Join-Path $project '.agents/skills/unity-expert'

function Assert-InstallFailure([string] $Pattern, [string] $Zip) {
    try {
        & $installer -ArchivePath $Zip
    } catch {
        if ($_.Exception.Message -notmatch $Pattern) { throw }
        return
    }
    throw "Expected installation to fail with $Pattern."
}

function Assert-NoStaging {
    if (Get-ChildItem -LiteralPath $project -Force -Filter '.unity-expert-install-*') {
        throw 'Staging files were left behind.'
    }
}

$null = New-Item -ItemType Directory -Path $project
Push-Location -LiteralPath $project
try {
    Assert-InstallFailure 'Unity project root' $archive
    if (Get-ChildItem -Force) { throw 'Wrote files outside a Unity project.' }

    foreach ($dir in 'Assets','Packages','ProjectSettings','.codex','.agents/skills/another-skill') {
        $null = [IO.Directory]::CreateDirectory((Join-Path $project $dir))
    }
    Set-Content -LiteralPath 'ProjectSettings/ProjectVersion.txt' -Value 'm_EditorVersion: 6000.3.26f1'
    Set-Content -LiteralPath 'Packages/manifest.json' -Value '{"dependencies":{}}'
    Set-Content -LiteralPath '.codex/config.toml' -Value '# project settings'
    Set-Content -LiteralPath '.agents/skills/another-skill/SKILL.md' -Value 'keep me'
    $saved = Get-ChildItem -LiteralPath $project -Recurse -File -Force |
        ForEach-Object { Get-FileHash -LiteralPath $_.FullName }

    Set-Content -LiteralPath 'damaged.zip' -Value 'invalid release'
    Assert-InstallFailure 'SHA-256 mismatch' 'damaged.zip'
    Assert-NoStaging
    if (Test-Path -LiteralPath $target) { throw 'Installed a corrupted archive.' }

    & $installer -ArchivePath $archive
    $exe = Join-Path $target 'bin/unity-expert.exe'
    $context = & $exe project-context $project | ConvertFrom-Json
    if ($LASTEXITCODE -ne 0 -or $context.editor_version -ne '6000.3.26f1') {
        throw 'Installed CLI could not identify the test project.'
    }
    if (Test-Path -LiteralPath 'Packages/com.unityexpert.editor') { throw 'Installed optional Editor package.' }

    $skill = Join-Path $target 'SKILL.md'
    Add-Content -LiteralPath $skill -Value '# local edits'
    $custom = (Get-FileHash -LiteralPath $skill).Hash
    # A missing archive proves the installer exits before fetching anything.
    & $installer -ArchivePath 'does-not-exist.zip'
    if ((Get-FileHash -LiteralPath $skill).Hash -ne $custom) { throw 'Overwrote local edits.' }

    Rename-Item -LiteralPath $skill -NewName 'saved.md'
    Assert-InstallFailure 'without SKILL.md' $archive
    if (Test-Path -LiteralPath $skill) { throw 'Merged into a partial installation.' }
    foreach ($file in $saved) {
        if ((Get-FileHash -LiteralPath $file.Path).Hash -ne $file.Hash) {
            throw "Unexpected change to $($file.Path)"
        }
    }
    Assert-NoStaging
    Write-Output 'Installer checks passed.'
} finally {
    Pop-Location
    $item = Get-Item -LiteralPath $project -Force
    if ($item.FullName -eq $project -and $item.Name -eq $name -and
        $item.Parent.FullName -eq $temp.TrimEnd('\') -and
        -not ($item.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        Remove-Item -LiteralPath $item.FullName -Recurse -Force
    }
}
