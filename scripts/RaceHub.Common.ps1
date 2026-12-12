$expectedRaceHubHash = 'F2DCA300E69320AAFDDAD0A74546FB9A44156A49E9D463DB5E1B59A2C978A15E'

function Get-RaceHubDefaultDirectory {
    $product = 'RaceHub' + [char]0x2122
    foreach ($programFiles in @($env:ProgramW6432, $env:ProgramFiles, ${env:ProgramFiles(x86)}) | Where-Object { $_ } | Select-Object -Unique) {
        Join-Path $programFiles "Asetek SimSports\$product"
    }
}

function Get-RaceHubPlayerDirectory {
    param([string[]]$Path)

    foreach ($location in $Path) {
        $item = Get-Item -LiteralPath $location -ErrorAction SilentlyContinue
        if (-not $item) { continue }
        $folder = if ($item.PSIsContainer) { $item.FullName } else { $item.DirectoryName }
        foreach ($candidate in @($folder, (Join-Path $folder 'Build'), (Join-Path $folder 'Application Folder/Build'))) {
            if (Test-Path -LiteralPath (Join-Path $candidate 'UnityPlayer.dll') -PathType Leaf) {
                $candidate
            }
        }
    }
}

function Get-RaceHubPlayer {
    param([string[]]$Path)

    foreach ($location in $Path) {
        $item = Get-Item -LiteralPath $location -ErrorAction SilentlyContinue
        if (-not $item) { continue }
        foreach ($directory in Get-RaceHubPlayerDirectory -Path $item.FullName) {
            foreach ($data in Get-ChildItem -LiteralPath $directory -Directory -Filter '*_Data') {
                $stem = $data.Name.Substring(0, $data.Name.Length - '_Data'.Length)
                $executable = Join-Path $directory "$stem.exe"
                if (-not $item.PSIsContainer -and $executable -ne $item.FullName) { continue }
                [pscustomobject]@{
                    Directory = $directory
                    Executable = $executable
                    Assembly = Join-Path $data.FullName 'Managed/Assembly-CSharp.dll'
                }
            }
        }
    }
}

function Get-RaceHubBuildHash {
    param([string]$Assembly)
    (Get-FileHash -LiteralPath $Assembly -Algorithm SHA256).Hash
}

function Get-SimulatorIdentity {
    param([string]$Language = 'it')

    $identity = [Security.Principal.WindowsIdentity]::GetCurrent()
    $sessionId = (Get-Process -Id $PID).SessionId
    $desktopSids = @(Get-CimInstance Win32_Process -Filter "Name = 'explorer.exe' AND SessionId = $sessionId" |
        ForEach-Object {
            $owner = Invoke-CimMethod -InputObject $_ -MethodName GetOwnerSid
            if ($owner.ReturnValue -eq 0) { $owner.Sid }
        } | Select-Object -Unique)
    if ($sessionId -eq 0 -or $desktopSids.Count -ne 1 -or $desktopSids[0] -ne $identity.User.Value) {
        if ($Language -eq 'en') {
            throw 'Run OpenRace from the simulator Windows session and approve UAC with the same account as the desktop.'
        }
        throw 'Esegui OpenRace dalla sessione Windows del simulatore e conferma UAC con lo stesso account del desktop.'
    }
    $identity
}
