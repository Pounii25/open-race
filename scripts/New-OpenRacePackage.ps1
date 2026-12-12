#Requires -Version 5.1
[CmdletBinding()]
param([string]$OutputPath = 'OpenRace-Windows.zip')

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$zip = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputPath)
if (Test-Path -LiteralPath $zip) { throw "File gia esistente: $zip" }

$files = [ordered]@{
    'README.md' = 'README.md'
    'LICENSE' = 'LICENSE'
    'scripts/Install-OpenRace.ps1' = 'Install-OpenRace.ps1'
    'scripts/RaceHub.Common.ps1' = 'RaceHub.Common.ps1'
    'scripts/Set-RaceHubElevatedStartup.ps1' = 'Set-RaceHubElevatedStartup.ps1'
    'scripts/Diagnose-RaceHub.ps1' = 'Diagnose-RaceHub.ps1'
    'src/RaceHub.Preloader/bin/Release/net472/OpenRace.RaceHub.Preloader.dll' = 'RaceHub/BepInEx/patchers/OpenRace.RaceHub.Preloader.dll'
    'src/RaceHub/bin/Release/net472/OpenRace.RaceHub.dll' = 'RaceHub/BepInEx/plugins/OpenRace.RaceHub.dll'
    'src/SimHub/bin/Release/net48/OpenRace.SimHub.dll' = 'SimHub/OpenRace.SimHub.dll'
    'presets/Forte Formula Pro.atsrdevice' = 'ATSR/Forte Formula Pro.atsrdevice'
    'presets/Forte Formula Pro.atsreffects' = 'ATSR/Forte Formula Pro.atsreffects'
    'presets/Forte Formula Pro.atsrcustom' = 'ATSR/Forte Formula Pro.atsrcustom'
}

$missing = @($files.Keys | Where-Object { -not (Test-Path -LiteralPath (Join-Path $root $_) -PathType Leaf) })
if ($missing.Count) {
    throw "File mancanti. Esegui le build Release indicate nel README:`n  $($missing -join "`n  ")"
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
$stage = Join-Path ([IO.Path]::GetTempPath()) ('OpenRace-package-' + [guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($stage)
try {
    foreach ($entry in $files.GetEnumerator()) {
        $destination = Join-Path $stage $entry.Value
        [void][IO.Directory]::CreateDirectory((Split-Path -Parent $destination))
        [IO.File]::Copy((Join-Path $root $entry.Key), $destination)
    }
    [IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip)
    Write-Output $zip
} finally {
    Remove-Item -LiteralPath $stage -Recurse -Force
}
