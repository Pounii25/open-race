[CmdletBinding()]
param([string]$RaceHubDirectory)

$ErrorActionPreference = 'Stop'
$expectedHash = 'F2DCA300E69320AAFDDAD0A74546FB9A44156A49E9D463DB5E1B59A2C978A15E'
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

$playerFolders = @($folders | ForEach-Object {
    $_
    Join-Path $_ 'Build'
} | Sort-Object -Unique | Where-Object {
    Test-Path -LiteralPath (Join-Path $_ 'UnityPlayer.dll') -PathType Leaf
})

if ($playerFolders.Count -eq 0) {
    Write-Output 'Unity player folder not found. Open RaceHub or pass -RaceHubDirectory with its installation folder.'
    exit 1
}

foreach ($folder in $playerFolders) {
    Write-Output ""
    Write-Output "Unity player folder: $folder"
    $dataFolders = @(Get-ChildItem -LiteralPath $folder -Directory -Filter '*_Data' | Where-Object {
        Test-Path -LiteralPath (Join-Path $_.FullName 'Managed/Assembly-CSharp.dll') -PathType Leaf
    })
    if ($dataFolders.Count -eq 0) {
        Write-Output '  No *_Data/Managed/Assembly-CSharp.dll found here.'
    }
    foreach ($data in $dataFolders) {
        $stem = $data.Name.Substring(0, $data.Name.Length - '_Data'.Length)
        $executable = Join-Path $folder "$stem.exe"
        $managedAssembly = Join-Path $data.FullName 'Managed/Assembly-CSharp.dll'
        $hash = (Get-FileHash -LiteralPath $managedAssembly -Algorithm SHA256).Hash
        $status = if ($hash -eq $expectedHash) { 'supported RaceHub 4.5.2 build' } else { 'different build' }
        Write-Output "  Assembly SHA256: $hash ($status)"
        if (Test-Path -LiteralPath $executable -PathType Leaf) {
            Write-Output "  Unity executable: $executable"
        } else {
            Write-Output "  No executable with the same base name as $($data.Name)."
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
