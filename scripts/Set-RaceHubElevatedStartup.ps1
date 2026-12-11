#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [string]$RaceHubExecutable,
    [switch]$Remove
)

$ErrorActionPreference = 'Stop'
$identity = [Security.Principal.WindowsIdentity]::GetCurrent()
$taskName = 'OpenRace - RaceHub at sign-in - ' + $identity.User.Value
$taskPath = '\'

if ($Remove) {
    $task = Get-ScheduledTask -TaskName $taskName -TaskPath $taskPath -ErrorAction SilentlyContinue
    if ($task) {
        Unregister-ScheduledTask -InputObject $task -Confirm:$false
    }
    Write-Output 'Avvio pianificato rimosso. Puoi riattivare Avvia con Windows in RaceHub.'
    return
}

$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$builtInStartup = Get-ItemProperty -LiteralPath $runKey -Name RaceHub -ErrorAction SilentlyContinue
if ($builtInStartup.RaceHub) {
    throw 'Disattiva Avvia con Windows nelle impostazioni di RaceHub, chiudi RaceHub e rilancia lo script.'
}

$product = 'RaceHub' + [char]0x2122
if (-not $RaceHubExecutable) {
    $RaceHubExecutable = Join-Path $env:ProgramFiles "Asetek SimSports\$product\Application Folder\Build\$product.exe"
}

$executable = Get-Item -LiteralPath $RaceHubExecutable
if ($executable.PSIsContainer -or $executable.Name -ne "$product.exe" -or
    -not (Test-Path -LiteralPath (Join-Path $executable.DirectoryName 'UnityPlayer.dll') -PathType Leaf)) {
    throw 'Indica con -RaceHubExecutable il percorso del file RaceHub nella cartella Build, accanto a UnityPlayer.dll.'
}

$action = New-ScheduledTaskAction -Execute $executable.FullName -WorkingDirectory $executable.DirectoryName
$trigger = New-ScheduledTaskTrigger -AtLogOn -User $identity.Name
$principal = New-ScheduledTaskPrincipal -UserId $identity.Name -LogonType Interactive -RunLevel Highest
$settings = New-ScheduledTaskSettingsSet -MultipleInstances IgnoreNew -ExecutionTimeLimit ([TimeSpan]::Zero)
Register-ScheduledTask -TaskName $taskName -TaskPath $taskPath -Action $action -Trigger $trigger `
    -Principal $principal -Settings $settings -Description 'Starts the installed RaceHub with highest privileges at sign-in.' `
    -Force | Out-Null

Write-Output "Avvio al login configurato per $($identity.Name)."
if (Get-Process -Name $executable.BaseName -ErrorAction SilentlyContinue) {
    Write-Output 'RaceHub e gia aperto. Chiudilo dall''area di notifica, poi accedi di nuovo a Windows per provare.'
    return
}

Start-ScheduledTask -TaskName $taskName -TaskPath $taskPath
Write-Output 'Avvio di prova richiesto. Controlla gli effetti ATSR e verifica di nuovo al prossimo login.'
