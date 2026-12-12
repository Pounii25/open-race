[CmdletBinding()]
param([string]$RaceHubDirectory)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'RaceHub.Common.ps1')
$running = @()
$folders = @()

if ($RaceHubDirectory) {
    $item = Get-Item -LiteralPath $RaceHubDirectory
    $folders += if ($item.PSIsContainer) { $item.FullName } else { $item.DirectoryName }
} else {
    $running = @(Get-Process | Where-Object {
        $_.ProcessName -like '*RaceHub*' -or $_.MainWindowTitle -like '*RaceHub*'
    })
    foreach ($process in $running) {
        if ($process.Path) {
            Write-Output ("Process {0} (PID {1}) - {2}" -f $process.ProcessName, $process.Id, $process.Path)
            $folders += Split-Path -LiteralPath $process.Path
        } else {
            Write-Output ("Process {0} (PID {1}) - executable path unavailable" -f $process.ProcessName, $process.Id)
        }
    }
}

$playerFolders = @(Get-RaceHubPlayerDirectory -Path $folders | Sort-Object -Unique)

if ($playerFolders.Count -eq 0) {
    Write-Output 'Unity player folder not found. Open RaceHub or pass -RaceHubDirectory with its installation folder.'
    exit 1
}

foreach ($folder in $playerFolders) {
    Write-Output ""
    Write-Output "Unity player folder: $folder"
    $players = @(Get-RaceHubPlayer -Path $folder | Where-Object Directory -EQ $folder)
    if (-not $players.Count) {
        Write-Output '  No *_Data folder found here.'
    }
    foreach ($player in $players) {
        if (Test-Path -LiteralPath $player.Assembly -PathType Leaf) {
            $hash = Get-RaceHubBuildHash $player.Assembly
            $status = if ($hash -eq $expectedRaceHubHash) { 'supported RaceHub 4.5.2 build' } else { 'different build' }
            Write-Output "  Assembly SHA256: $hash ($status)"
        } else {
            Write-Output "  Missing assembly: $($player.Assembly)"
        }
        if (Test-Path -LiteralPath $player.Executable -PathType Leaf) {
            Write-Output "  Unity executable: $($player.Executable)"
        } else {
            Write-Output "  Missing executable: $($player.Executable)"
        }
    }

    foreach ($relative in @('winhttp.dll', 'doorstop_config.ini', 'BepInEx/core/BepInEx.Preloader.dll',
            'BepInEx/config/BepInEx.cfg', 'BepInEx/patchers/OpenRace.RaceHub.Preloader.dll',
            'BepInEx/plugins/OpenRace.RaceHub.dll')) {
        $path = Join-Path $folder $relative
        $state = if (Test-Path -LiteralPath $path -PathType Leaf) { 'present' } else { 'missing' }
        if ($state -eq 'present' -and $relative -like '*/OpenRace.*.dll') {
            $state += ' (' + (Get-Item -LiteralPath $path).VersionInfo.FileVersion + ')'
        }
        Write-Output "  ${relative}: $state"
    }

    foreach ($process in $running | Where-Object { $_.Path -and (Split-Path -LiteralPath $_.Path) -eq $folder }) {
        try {
            $modules = @($process.Modules | Where-Object { $_.ModuleName -in @('winhttp.dll', 'version.dll') })
            foreach ($module in $modules) {
                Write-Output "  Module loaded by PID $($process.Id): $($module.FileName)"
            }
        } catch {
            Write-Output "  Could not read modules for PID $($process.Id)."
        }
    }

    $bepInEx = Join-Path $folder 'BepInEx'
    $logs = @()
    if (Test-Path -LiteralPath $bepInEx -PathType Container) {
        $logs += Get-ChildItem -LiteralPath $bepInEx -File -Filter 'LogOutput.log*'
    }
    $logs += Get-ChildItem -LiteralPath $folder -File -Filter 'preloader_*.log'
    if ($logs.Count -eq 0) {
        Write-Output '  No BepInEx or preloader log found.'
    } else {
        foreach ($log in $logs | Sort-Object LastWriteTime -Descending | Select-Object -First 2) {
            Write-Output "  Log: $($log.FullName) ($($log.LastWriteTime))"
            Get-Content -LiteralPath $log.FullName -Tail 30
        }
    }
}
