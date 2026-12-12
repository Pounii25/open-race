#Requires -Version 5.1
#Requires -RunAsAdministrator
[CmdletBinding()]
param(
    [string]$RaceHubExecutable,
    [switch]$Remove,
    [ValidateSet('it', 'en')]
    [string]$Language = 'it'
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'RaceHub.Common.ps1')

$taskText = if ($Language -eq 'en') {
    @{
        Disabled = 'Task disabled. Expected: enabled.'
        Actions = 'Actions: {0} of type {1}. Expected: one executable action.'
        Executable = 'Executable: "{0}". Expected: "{1}".'
        Directory = 'Working directory: "{0}". Expected: "{1}".'
        Arguments = 'Arguments: "{0}". Expected: none.'
        Triggers = 'Triggers: {0} of type {1}. Expected: one sign-in trigger.'
        TriggerDisabled = 'Sign-in trigger disabled. Expected: enabled.'
        TriggerUser = 'Trigger user: "{0}". Expected: "{1}".'
        TriggerTiming = 'Trigger expiration: "{0}", repetition: "{1}". Expected: at sign-in without expiration or repetition.'
        Account = 'Task account: "{0}", group: "{1}". Expected: "{2}".'
        LogonType = 'Logon type: "{0}". Expected: Interactive.'
        Privileges = 'Privileges: "{0}". Expected: Highest.'
        Duplicates = 'More than one task is named "{0}" in these folders: {1}. Resolve the duplicate in Task Scheduler.'
        Removed = 'Scheduled startup removed. You can turn Start with Windows back on in RaceHub.'
        InvalidExecutable = 'Use -RaceHubExecutable to specify the RaceHub executable next to UnityPlayer.dll.'
        Differences = 'Differences in task {0}'
        Update = '  Update this task? [Enter/Y] Update   [N] Cancel'
        YesPattern = '^(y|yes)?$'
        UpdateCancelled = 'Task update cancelled. Run the script again to resume.'
        Configured = 'Startup at sign-in configured for {0}.'
        AlreadyConfigured = 'Startup at sign-in is already configured for {0}.'
        AlreadyRunning = 'RaceHub is already running. Quit it from the notification area, then sign in to Windows again to test.'
        StartRequested = 'RaceHub test launch requested.'
    }
} else {
    @{
        Disabled = 'Attività disabilitata. Atteso: abilitata.'
        Actions = 'Azioni: {0} di tipo {1}. Attesa: una sola azione di avvio.'
        Executable = 'Eseguibile: «{0}». Atteso: «{1}».'
        Directory = 'Directory di lavoro: «{0}». Attesa: «{1}».'
        Arguments = 'Argomenti: «{0}». Attesi: nessuno.'
        Triggers = 'Trigger: {0} di tipo {1}. Atteso: un solo trigger al login.'
        TriggerDisabled = $taskText.TriggerDisabled
        TriggerUser = 'Utente del trigger: «{0}». Atteso: «{1}».'
        TriggerTiming = 'Scadenza trigger: «{0}», ripetizione: «{1}». Atteso: al login, senza scadenza o ripetizione.'
        Account = 'Account dell’’attività: «{0}», gruppo: «{1}». Atteso: «{2}».'
        LogonType = 'Tipo di accesso: «{0}». Atteso: Interactive.'
        Privileges = 'Privilegi: «{0}». Attesi: Highest.'
        Duplicates = 'Più attività si chiamano «{0}» nelle cartelle {1}. Risolvi il duplicato in Utilità di pianificazione.'
        Removed = 'Avvio pianificato rimosso. Puoi riattivare Avvia con Windows in RaceHub.'
        InvalidExecutable = 'Indica con -RaceHubExecutable il percorso dell’’eseguibile RaceHub accanto a UnityPlayer.dll.'
        Differences = 'Differenze nell’’attività {0}'
        Update = '  Aggiornare questa attività? [Invio/S] Aggiorna   [N] Annulla'
        YesPattern = '^(s|si|sì)?$'
        UpdateCancelled = 'Aggiornamento dell’’attività annullato. Riesegui lo script per riprendere.'
        Configured = 'Avvio al login configurato per {0}.'
        AlreadyConfigured = 'Avvio al login già configurato per {0}.'
        AlreadyRunning = 'RaceHub è già aperto. Chiudilo dall’’area di notifica, poi accedi di nuovo a Windows per provare.'
        StartRequested = 'Avvio di prova di RaceHub richiesto.'
    }
}

function Test-TaskUser {
    param([string]$TaskUser, $Identity)

    if ($TaskUser -in @($Identity.Name, $Identity.User.Value)) { return $true }
    if (-not $TaskUser) { return $false }
    try {
        $sid = ([Security.Principal.NTAccount]::new($TaskUser)).Translate([Security.Principal.SecurityIdentifier])
        return $sid.Value -eq $Identity.User.Value
    } catch [Security.Principal.IdentityNotMappedException] {
        return $false
    }
}

function Get-RaceHubTaskDifference {
    param($Task, $Executable, $Identity)

    if (-not $Task.Settings.Enabled) { $taskText.Disabled }

    $actions = @($Task.Actions)
    if ($actions.Count -ne 1 -or $actions[0].CimClass.CimClassName -ne 'MSFT_TaskExecAction') {
        $taskText.Actions -f $actions.Count, ($actions.CimClass.CimClassName -join ', ')
    } else {
        $action = $actions[0]
        if ($action.Execute -ne $Executable.FullName) {
            $taskText.Executable -f $action.Execute, $Executable.FullName
        }
        if ($action.WorkingDirectory -ne $Executable.DirectoryName) {
            $taskText.Directory -f $action.WorkingDirectory, $Executable.DirectoryName
        }
        if ($action.Arguments) { $taskText.Arguments -f $action.Arguments }
    }

    $triggers = @($Task.Triggers)
    if ($triggers.Count -ne 1 -or $triggers[0].CimClass.CimClassName -ne 'MSFT_TaskLogonTrigger') {
        $taskText.Triggers -f $triggers.Count, ($triggers.CimClass.CimClassName -join ', ')
    } else {
        $trigger = $triggers[0]
        if (-not $trigger.Enabled) { $taskText.TriggerDisabled }
        if (-not (Test-TaskUser $trigger.UserId $Identity)) {
            $taskText.TriggerUser -f $trigger.UserId, $Identity.Name
        }
        if ($trigger.EndBoundary -or $trigger.Repetition.Interval) {
            $taskText.TriggerTiming -f $trigger.EndBoundary, $trigger.Repetition.Interval
        }
    }

    if (-not (Test-TaskUser $Task.Principal.UserId $Identity) -or $Task.Principal.GroupId) {
        $taskText.Account -f $Task.Principal.UserId, $Task.Principal.GroupId, $Identity.Name
    }
    if ($Task.Principal.LogonType -ne 'Interactive') {
        $taskText.LogonType -f $Task.Principal.LogonType
    }
    if ($Task.Principal.RunLevel -ne 'Highest') {
        $taskText.Privileges -f $Task.Principal.RunLevel
    }
}

$identity = Get-SimulatorIdentity -Language $Language
$taskName = 'OpenRace - RaceHub at sign-in - ' + $identity.User.Value
$matchesByName = @(Get-ScheduledTask | Where-Object TaskName -EQ $taskName)
if ($matchesByName.Count -gt 1) {
    throw ($taskText.Duplicates -f $taskName, ($matchesByName.TaskPath -join ', '))
}
$task = $matchesByName | Select-Object -First 1
$taskPath = if ($task) { $task.TaskPath } else { '\' }

if ($Remove) {
    if ($task) { Unregister-ScheduledTask -InputObject $task -Confirm:$false }
    Write-Host $taskText.Removed
    return
}

if (-not $RaceHubExecutable) {
    $product = 'RaceHub' + [char]0x2122
    $RaceHubExecutable = Get-RaceHubDefaultDirectory | ForEach-Object {
        Join-Path $_ "Application Folder/Build/$product.exe"
    } | Where-Object { Test-Path -LiteralPath $_ -PathType Leaf } | Select-Object -First 1
}
if (-not $RaceHubExecutable) {
    throw $taskText.InvalidExecutable
}
$executable = Get-Item -LiteralPath $RaceHubExecutable
if ($executable.PSIsContainer -or $executable.Extension -ne '.exe' -or
    -not (Test-Path -LiteralPath (Join-Path $executable.DirectoryName 'UnityPlayer.dll') -PathType Leaf)) {
    throw $taskText.InvalidExecutable
}

$differences = @()
if ($task) {
    $differences = @(Get-RaceHubTaskDifference $task $executable $identity)
    if ($differences.Count) {
        Write-Host ('  ! ' + ($taskText.Differences -f "$taskPath$taskName")) -ForegroundColor Yellow
        $differences | ForEach-Object { Write-Host "  - $_" }
        $answer = Read-Host $taskText.Update
        if ($null -eq $answer -or $answer -notmatch $taskText.YesPattern) {
            throw $taskText.UpdateCancelled
        }
    }
}

if (-not $task -or $differences.Count) {
    $action = New-ScheduledTaskAction -Execute $executable.FullName -WorkingDirectory $executable.DirectoryName
    $trigger = New-ScheduledTaskTrigger -AtLogOn -User $identity.Name
    $principal = New-ScheduledTaskPrincipal -UserId $identity.Name -LogonType Interactive -RunLevel Highest
    $settings = New-ScheduledTaskSettingsSet -MultipleInstances IgnoreNew -ExecutionTimeLimit ([TimeSpan]::Zero) `
        -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
    Register-ScheduledTask -TaskName $taskName -TaskPath $taskPath -Action $action -Trigger $trigger `
        -Principal $principal -Settings $settings -Description 'Starts the installed RaceHub with highest privileges at sign-in.' `
        -Force:([bool]$task) | Out-Null
    Write-Host ('  [OK] ' + ($taskText.Configured -f $identity.Name)) -ForegroundColor Green
} else {
    Write-Host ('  [OK] ' + ($taskText.AlreadyConfigured -f $identity.Name)) -ForegroundColor Green
}

if (Get-Process -Name $executable.BaseName -ErrorAction SilentlyContinue) {
    Write-Host ('  ! ' + $taskText.AlreadyRunning) -ForegroundColor Yellow
    return
}
Start-ScheduledTask -TaskName $taskName -TaskPath $taskPath
Write-Host ('  [OK] ' + $taskText.StartRequested) -ForegroundColor Green
