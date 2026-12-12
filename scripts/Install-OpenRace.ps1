#Requires -Version 5.1
[CmdletBinding()]
param(
    [string]$RaceHubPath,
    [string]$SimHubPath,
    [Parameter(DontShow)]
    [string]$ElevatedForSid,
    [Parameter(DontShow)]
    [ValidateSet('it', 'en')]
    [string]$Language = 'it'
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'RaceHub.Common.ps1')

$package = $PSScriptRoot
$startupScript = Join-Path $PSScriptRoot 'Set-RaceHubElevatedStartup.ps1'
$dlls = @(
    @{ App = 'RaceHub'; File = 'BepInEx/patchers/OpenRace.RaceHub.Preloader.dll' }
    @{ App = 'RaceHub'; File = 'BepInEx/plugins/OpenRace.RaceHub.dll' }
    @{ App = 'SimHub'; File = 'OpenRace.SimHub.dll' }
)
$presetFolder = Join-Path $package 'ATSR'

function Get-OpenRaceMessages {
    param([string]$Language)

    if ($Language -eq 'en') {
        return @{
            Prerequisites = 'Check prerequisites'
            RaceHubSetup = 'Prepare RaceHub'
            CopyFiles = 'Install files'
            Startup = 'Elevated RaceHub startup'
            SimHubSetup = 'Setup and test'
            WheelCheck = 'Forte Formula Pro'
            DisableStartup = 'Start with Windows'
            CloseApps = 'Close the applications'
            Elevation = 'UAC confirmation'
            LaunchCheck = 'RaceHub launch test'
            Features = 'SimHub features'
            WheelLayout = 'Wheel layout'
            Presets = 'Optional presets'
            LedTest = 'ATSR source and LED test'
            Display = 'Physical display, RPM and flags (optional)'
            Done = 'Installation complete'
            Continue = '  [Enter] Continue'
            Confirm = '  [Enter/Y] Confirm   [N] Cancel'
            YesPattern = '^(y|yes)?$'
            Cancelled = 'Setup cancelled. Run the installer again to resume.'
            PackageMissing = 'The OpenRace package is incomplete. Extract the compiled ZIP. Missing files:'
            RaceHubMissingFiles = 'RaceHub is incomplete. Missing files: {0}'
            RaceHubHash = 'Unsupported RaceHub build at {0}. Found SHA-256: {1}. Expected for RaceHub 4.5.2: {2}.'
            RaceHubRequirement = 'the verified RaceHub 4.5.2 build, including UnityPlayer.dll and its Unity executable'
            MultipleInstalls = 'Found more than one {0} installation:'
            RequirementMissing = 'Missing prerequisite: {0}. Paths checked: {1}.'
            AppPathPrompt = '{0} folder or executable path (Enter to exit)'
            AppPathCancelled = 'Setup paused. Install or locate {0} and try again.'
            AppsRunning = 'Processes still running: {0}.'
            CloseAndRetry = 'Quit RaceHub from the notification area and close SimHub. Check again?'
            AlreadyInstalled = 'Already installed: {0}'
            Installed = 'Installed: {0}'
            LoaderExists = 'BepInEx is already installed. Its configuration was kept.'
            LoaderDownload = 'Downloading BepInEx 5.4.23.6 Windows x64 from the official release.'
            LoaderDownloadFailed = 'Could not download BepInEx from {0}. {1}'
            LoaderChecksum = 'Invalid checksum for {0}. BepInEx installation stopped.'
            LoaderPartial = 'Partial BepInEx installation with a different DLL: {0}. Restore the existing loader before continuing.'
            LoaderInstalled = 'BepInEx 5.4.23.6 installed.'
            BackupMismatch = 'The backup {0} does not match the DLL being replaced.'
            DllProgress = 'OpenRace DLLs'
            DoorstopDisabled = 'Doorstop is disabled. To load OpenRace, close RaceHub, set enabled = true in [General], then run the test again.'
            WindowsRequired = 'Run the installer in Windows PowerShell on Windows x64.'
            SameAccount = 'Use UAC to elevate the same Windows account you use for the simulator.'
            Busy = 'Another OpenRace installation is running.'
            PathsChanged = 'Application paths or builds have changed. Restart the installer.'
            NormalConsole = 'Run the installer from a regular Windows PowerShell window. A UAC prompt will appear when it is time to copy files.'
            AtsrMissing = 'ATSR-Hub EVO is missing: {0}. Install the plugin from https://github.com/ATSR-Alex/ATSR-Hub-EVO/releases and run setup again.'
            RaceHubFound = 'RaceHub 4.5.2 verified'
            SimHubFound = 'SimHub found'
            AtsrFound = 'ATSR-Hub EVO found'
            OpenRaceHub = 'Open RaceHub from your usual shortcut.'
            WheelPrompt = 'With RaceHub open and the wheel connected, does RaceHub show Forte Formula Pro?'
            StartupPrompt = 'In RaceHub, open Settings and turn off Start with Windows. Is it off?'
            CloseInstruction = 'Quit RaceHub from the notification area and close SimHub.'
            AppsClosed = 'RaceHub and SimHub are closed.'
            UacPrompt = 'Approve UAC with the {0} account. Steps 3 and 4 continue in the elevated window.'
            WorkerStopped = 'The elevated stage ended early. Run the installer again to resume.'
            TrialPrompt = 'In the RaceHub window started by the scheduled task, is Forte Formula Pro still detected?'
            Finished = 'OpenRace was installed successfully.'
            NextSignIn = 'At your next Windows sign-in, verify that RaceHub starts automatically.'
            ReturnPrompt = '  [Enter] Return to the installer window'
            FeaturesPrompt = 'Are both features enabled, and is the OpenRace page visible?'
            LayoutPrompt = 'Is the wheel profile listed in Device Hub?'
            PresetsPrompt = '  [Enter] Continue with or without importing the presets'
            LedPrompt = 'Have you verified the active source and tested a physical LED?'
        }
    }

    @{
        Prerequisites = 'Controllo dei prerequisiti'
        RaceHubSetup = 'Preparazione di RaceHub'
        CopyFiles = 'Installazione dei file'
        Startup = 'Avvio elevato di RaceHub'
        SimHubSetup = 'Configurazione e prova'
        WheelCheck = 'Forte Formula Pro'
        DisableStartup = 'Avvia con Windows'
        CloseApps = 'Chiusura delle applicazioni'
        Elevation = 'Conferma UAC'
        LaunchCheck = 'Prova di avvio di RaceHub'
        Features = 'Funzioni SimHub'
        WheelLayout = 'Layout del volante'
        Presets = 'Preset facoltativi'
        LedTest = 'Sorgente ATSR e prova LED'
        Display = 'Display, RPM e bandiere fisici (facoltativi)'
        Done = 'Installazione completata'
        Continue = '  [Invio] Continua'
        Confirm = '  [Invio/S] Conferma   [N] Interrompi'
        YesPattern = '^(s|si|sì)?$'
        Cancelled = 'Procedura interrotta. Puoi rieseguire l’’installer per riprendere.'
        PackageMissing = 'Pacchetto OpenRace incompleto. Estrai lo ZIP compilato. File mancanti:'
        RaceHubMissingFiles = 'RaceHub incompleto. File mancanti: {0}'
        RaceHubHash = 'Build RaceHub incompatibile in {0}. SHA-256 trovato: {1}. Atteso per RaceHub 4.5.2: {2}.'
        RaceHubRequirement = 'RaceHub 4.5.2 verificato, con UnityPlayer.dll e il suo eseguibile Unity'
        MultipleInstalls = 'Trovate più installazioni di {0}:'
        RequirementMissing = 'Prerequisito mancante: {0}. Percorsi controllati: {1}.'
        AppPathPrompt = 'Percorso della cartella o dell’’eseguibile di {0} (Invio per uscire)'
        AppPathCancelled = 'Installazione sospesa. Installa o individua {0} e riprova.'
        AppsRunning = 'Processi ancora aperti: {0}.'
        CloseAndRetry = 'Chiudi RaceHub anche dall’’area di notifica e chiudi SimHub. Ricontrollare?'
        AlreadyInstalled = 'Già installato: {0}'
        Installed = 'Installato: {0}'
        LoaderExists = 'BepInEx già presente. Configurazione conservata.'
        LoaderDownload = 'Scarico BepInEx 5.4.23.6 Windows x64 dalla release ufficiale.'
        LoaderDownloadFailed = 'Download di BepInEx non riuscito da {0}. {1}'
        LoaderChecksum = 'Checksum non valido per {0}. Installazione di BepInEx interrotta.'
        LoaderPartial = 'Installazione BepInEx parziale con una DLL diversa: {0}. Ripristina il loader esistente prima di continuare.'
        LoaderInstalled = 'BepInEx 5.4.23.6 installato.'
        BackupMismatch = 'Il backup {0} non corrisponde alla DLL da sostituire.'
        DllProgress = 'DLL OpenRace'
        DoorstopDisabled = 'Doorstop risulta disattivato. Per caricare OpenRace, rimetti enabled = true in [General] a RaceHub chiuso e ripeti la prova.'
        WindowsRequired = 'Esegui l’’installer in Windows PowerShell su Windows x64.'
        SameAccount = 'UAC deve elevare lo stesso account Windows del simulatore.'
        Busy = 'Un’’altra installazione OpenRace è in corso.'
        PathsChanged = 'I percorsi o la build delle applicazioni sono cambiati. Riavvia l’’installer.'
        NormalConsole = 'Avvia l’’installer da una finestra normale di Windows PowerShell. Il flusso richiederà UAC al momento delle copie.'
        AtsrMissing = 'ATSR-Hub EVO mancante: {0}. Installa il plugin da https://github.com/ATSR-Alex/ATSR-Hub-EVO/releases e rilancia.'
        RaceHubFound = 'RaceHub 4.5.2 verificato'
        SimHubFound = 'SimHub trovato'
        AtsrFound = 'ATSR-Hub EVO trovato'
        OpenRaceHub = 'Apri RaceHub dal collegamento abituale.'
        WheelPrompt = 'Con RaceHub aperto e il volante collegato, RaceHub mostra Forte Formula Pro?'
        StartupPrompt = 'In RaceHub, apri Impostazioni e disattiva Avvia con Windows. È disattivato?'
        CloseInstruction = 'Chiudi RaceHub anche dall’’area di notifica e chiudi SimHub.'
        AppsClosed = 'RaceHub e SimHub chiusi.'
        UacPrompt = 'Conferma UAC con l’’account {0}. Le fasi 3 e 4 proseguono nella finestra elevata.'
        WorkerStopped = 'La fase elevata è terminata prima del completamento. Riesegui l’’installer per riprendere.'
        TrialPrompt = 'Nel RaceHub avviato dall’’attività, Forte Formula Pro è ancora riconosciuto?'
        Finished = 'OpenRace è stato installato correttamente.'
        NextSignIn = 'Al prossimo accesso verifica anche l’’avvio automatico di RaceHub.'
        ReturnPrompt = '  [Invio] Torna alla finestra dell’’installer'
        FeaturesPrompt = 'Le due funzioni sono attive e la pagina OpenRace è visibile?'
        LayoutPrompt = 'Il profilo del volante è presente nel Device Hub?'
        PresetsPrompt = '  [Invio] Continua anche senza importare i preset'
        LedPrompt = 'Hai verificato la sorgente attiva e provato un LED fisico?'
    }
}

function Clear-OpenRacePage {
    if (-not [Console]::IsOutputRedirected) { Clear-Host }
}

function Select-OpenRaceLanguage {
    do {
        Clear-OpenRacePage
        Write-Host @'
   ███                        ████
  █   █                       █   █
  █   █  ████    ███   ████   █   █   ███    ████   ███
  █   █  █   █  █   █  █   █  ████       █  █      █   █
  █   █  █   █  █████  █   █  █ █     ████  █      █████
  █   █  ████   █      █   █  █  █   █   █  █      █
   ███   █       ████  █   █  █   █   ████   ████   ████
         █
'@ -ForegroundColor Cyan
        Write-Host ''
        Write-Host '  Lingua / Language' -ForegroundColor Cyan
        Write-Host '  [1] Italiano'
        Write-Host '  [2] English'
        Write-Host ''
        $choice = (Read-Host '  1 / 2 [1]').Trim()
        if ($choice -eq '2') { return 'en' }
        if ($choice -in @('', '1')) { return 'it' }
    } while ($true)
}

function Show-OpenRacePage {
    param([int]$Number, [string]$Title, [string]$Subtitle, [switch]$Complete)

    Clear-OpenRacePage
    $progress = if ($Complete) { '■■■■■' } else { ('■' * ($Number - 1)) + '▣' + ('□' * (5 - $Number)) }
    Write-Host ''
    Write-Host '  OpenRace  /  Forte Formula Pro' -ForegroundColor Cyan
    Write-Host ('  ' + ('─' * 52)) -ForegroundColor Cyan
    Write-Host "  [$progress]  $Number/5  $Title" -ForegroundColor Cyan
    if ($Subtitle) { Write-Host "  $Subtitle" -ForegroundColor Cyan }
    Write-Host ''
}

function Write-OpenRaceStatus {
    param([string]$Message, [ValidateSet('Success', 'Info', 'Warning', 'Error')][string]$Level = 'Info')

    $badge = switch ($Level) {
        'Success' { @{ Symbol = '✓'; Color = 'Green' } }
        'Info'    { @{ Symbol = '•'; Color = 'Cyan' } }
        'Warning' { @{ Symbol = '!'; Color = 'Yellow' } }
        'Error'   { @{ Symbol = '×'; Color = 'Red' } }
    }
    Write-Host "  $($badge.Symbol) " -ForegroundColor $badge.Color -NoNewline
    Write-Host ($Message -replace '\r?\n', "`n    ")
}

function Show-OpenRaceCompletion {
    Show-OpenRacePage 5 $text.Done -Complete
    Write-Host "  ✓ $($text.Finished)" -ForegroundColor Green
    Write-OpenRaceStatus $text.NextSignIn

    # See you on track!
    Write-Host ''
    Write-Host @'
   ███                                                              █    █
  █                                              █                  █    █
  █     ██   ██    █  █  ██  █  █    ██  ███    ████ █ ██  ██   ███ █  █ █
   ██  █  █ █  █   █  █ █  █ █  █   █  █ █  █    █   ██      █ █    █ █  █
     █ ████ ████   █  █ █  █ █  █   █  █ █  █    █   █     ███ █    ██   █
     █ █    █       ███ █  █ █  █   █  █ █  █    █   █    █  █ █    █ █
  ███   ███  ███      █  ██   ███    ██  █  █     ██ █     ███  ███ █  █ █
                      █
                    ██
'@ -ForegroundColor Cyan
}

function Confirm-OpenRaceStep {
    param([string]$Prompt)
    Write-Host "  $Prompt" -ForegroundColor Yellow
    $answer = Read-Host $text.Confirm
    if ($null -eq $answer -or $answer -notmatch $text.YesPattern) {
        throw $text.Cancelled
    }
}

function Assert-OpenRacePackage {
    $required = @($startupScript)
    $required += $dlls | ForEach-Object { Join-Path $package "$($_.App)/$($_.File)" }
    $required += 'atsrdevice', 'atsreffects', 'atsrcustom' | ForEach-Object {
        Join-Path $presetFolder "Forte Formula Pro.$_"
    }
    $missing = @($required | Where-Object { -not (Test-Path -LiteralPath $_ -PathType Leaf) })
    if ($missing.Count) {
        throw "$($text.PackageMissing)`n  $($missing -join "`n  ")"
    }
}

function Resolve-ApplicationPath {
    param([string]$App, [string[]]$Candidates)

    $paths = @($Candidates | Where-Object { $_ } | Select-Object -Unique)
    if ($App -eq 'RaceHub') {
        $players = @(Get-RaceHubPlayer -Path $paths | Sort-Object Executable -Unique)
        foreach ($player in $players) {
            $missing = @($player.Executable, $player.Assembly | Where-Object {
                -not (Test-Path -LiteralPath $_ -PathType Leaf)
            })
            if ($missing.Count) {
                Write-OpenRaceStatus ($text.RaceHubMissingFiles -f ($missing -join ', ')) Warning
                continue
            }
            $hash = Get-RaceHubBuildHash $player.Assembly
            if ($hash -ne $expectedRaceHubHash) {
                Write-OpenRaceStatus ($text.RaceHubHash -f $player.Assembly, $hash, $expectedRaceHubHash) Warning
                continue
            }
            $player.Executable
        }
    } else {
        foreach ($path in $paths) {
            $item = Get-Item -LiteralPath $path -ErrorAction SilentlyContinue
            if (-not $item) { continue }
            if ($item.PSIsContainer) { $path = Join-Path $item.FullName 'SimHubWPF.exe' }
            if ((Split-Path -Leaf $path) -eq 'SimHubWPF.exe' -and (Test-Path -LiteralPath $path -PathType Leaf)) {
                (Get-Item -LiteralPath $path).FullName
            }
        }
    }
}

function Select-ApplicationPath {
    param([string]$App, [string[]]$Candidates)

    $requirement = if ($App -eq 'RaceHub') {
        $text.RaceHubRequirement
    } else { 'SimHubWPF.exe' }

    do {
        $matches = @(Resolve-ApplicationPath $App $Candidates | Select-Object -Unique)
        if ($matches.Count -eq 1) { return $matches[0] }
        if ($matches.Count -gt 1) {
            Write-OpenRaceStatus (($text.MultipleInstalls -f $App) + "`n" + ($matches -join "`n"))
        } else {
            Write-OpenRaceStatus ($text.RequirementMissing -f $requirement, ($Candidates -join ', ')) Warning
        }
        $inputPath = (Read-Host ($text.AppPathPrompt -f $App)).Trim().Trim('"')
        if (-not $inputPath) { throw ($text.AppPathCancelled -f $requirement) }
        Show-OpenRacePage 1 $text.Prerequisites $App
        $Candidates = @($inputPath)
    } while ($true)
}

function Get-OpenRaceProcesses {
    param([string]$RaceHub, [string]$SimHub)

    $names = @([IO.Path]::GetFileNameWithoutExtension($RaceHub), [IO.Path]::GetFileNameWithoutExtension($SimHub))
    Get-Process | Where-Object {
        $_.ProcessName -in $names -or $_.ProcessName -match '^(RaceHub.*|SimHub|SimHubWPF)$'
    }
}

function Wait-OpenRaceAppsClosed {
    param([string]$RaceHub, [string]$SimHub, [switch]$Preparation)

    do {
        $running = @(Get-OpenRaceProcesses $RaceHub $SimHub)
        if (-not $running.Count) { return }
        $processes = $running | ForEach-Object { "$($_.ProcessName) (PID $($_.Id))" }
        if ($Preparation) {
            Show-OpenRacePage 2 $text.RaceHubSetup $text.CloseApps
        } else {
            Show-OpenRacePage 3 $text.CopyFiles $text.CloseApps
        }
        Write-OpenRaceStatus ($text.AppsRunning -f ($processes -join ', ')) Warning
        Confirm-OpenRaceStep $text.CloseAndRetry
    } while ($true)
}

function Copy-OpenRaceFile {
    param([string]$Source, [string]$Destination, [switch]$Replace)

    $folder = Split-Path -Parent $Destination
    [void][IO.Directory]::CreateDirectory($folder)
    $temporary = Join-Path $folder ('.openrace-' + [guid]::NewGuid().ToString('N') + '.tmp')
    try {
        [IO.File]::Copy($Source, $temporary)
        if ($Replace) {
            [IO.File]::Replace($temporary, $Destination, [NullString]::Value)
        } else {
            [IO.File]::Move($temporary, $Destination)
        }
    } finally {
        [IO.File]::Delete($temporary)
    }
}

function Install-OpenRaceDll {
    param([string]$Source, [string]$Destination, [string]$AppDirectory)

    $existing = Test-Path -LiteralPath $Destination -PathType Leaf
    if ($existing) {
        $hash = (Get-FileHash -LiteralPath $Destination -Algorithm SHA256).Hash
        if ($hash -eq (Get-FileHash -LiteralPath $Source -Algorithm SHA256).Hash) {
            Unblock-File -LiteralPath $Destination
            Write-OpenRaceStatus ($text.AlreadyInstalled -f $Destination) Success
            return
        }

        $backup = Join-Path $AppDirectory "OpenRace-backups/$hash/$(Split-Path -Leaf $Destination)"
        if (-not (Test-Path -LiteralPath $backup -PathType Leaf)) {
            Copy-OpenRaceFile $Destination $backup
        }
        if ((Get-FileHash -LiteralPath $backup -Algorithm SHA256).Hash -ne $hash) {
            throw ($text.BackupMismatch -f $backup)
        }
        Write-OpenRaceStatus "Backup: $backup"
    }
    Copy-OpenRaceFile $Source $Destination -Replace:$existing
    Unblock-File -LiteralPath $Destination
    Write-OpenRaceStatus ($text.Installed -f $Destination) Success
}

function Initialize-BepInEx {
    param([string]$RaceHubDirectory, [string]$RaceHub, [string]$SimHub)

    $core = @('BepInEx/core/BepInEx.dll', 'BepInEx/core/BepInEx.Preloader.dll', 'doorstop_config.ini')
    $missing = @($core | Where-Object { -not (Test-Path -LiteralPath (Join-Path $RaceHubDirectory $_) -PathType Leaf) })
    $proxy = @('winhttp.dll', 'version.dll' | Where-Object {
        Test-Path -LiteralPath (Join-Path $RaceHubDirectory $_) -PathType Leaf
    })
    if (-not $missing.Count -and $proxy.Count) {
        Write-OpenRaceStatus $text.LoaderExists Success
        return
    }

    $asset = 'BepInEx_win_x64_5.4.23.6.zip'
    $url = "https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/$asset"
    $expectedZipHash = '6C57A714A892EFB4E9E1FEF63D608A3391F30EC984031C465404E4EE381A0755'
    $work = Join-Path ([IO.Path]::GetTempPath()) ('OpenRace-' + [guid]::NewGuid().ToString('N'))
    [void][IO.Directory]::CreateDirectory($work)
    try {
        Write-OpenRaceStatus $text.LoaderDownload
        $zip = Join-Path $work $asset
        $tls = [Net.ServicePointManager]::SecurityProtocol
        try {
            [Net.ServicePointManager]::SecurityProtocol = $tls -bor [Net.SecurityProtocolType]::Tls12
            Invoke-WebRequest -Uri $url -UseBasicParsing -OutFile $zip
        } catch {
            throw ($text.LoaderDownloadFailed -f $url, $_.Exception.Message)
        } finally {
            [Net.ServicePointManager]::SecurityProtocol = $tls
        }
        if ((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $expectedZipHash) {
            throw ($text.LoaderChecksum -f $asset)
        }

        $stage = Join-Path $work 'files'
        # ZipFile retains the hidden .doorstop_version entry as well.
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        [IO.Compression.ZipFile]::ExtractToDirectory($zip, $stage)
        $files = @(Get-ChildItem -LiteralPath $stage -File -Recurse -Force | Sort-Object { $_.Name -eq 'winhttp.dll' })

        # An interrupted install can add the remaining files. Never mix existing
        # binaries from a different partial installation with this distribution.
        foreach ($file in $files | Where-Object Extension -EQ '.dll') {
            $destination = Join-Path $RaceHubDirectory $file.FullName.Substring($stage.Length + 1)
            if ((Test-Path -LiteralPath $destination -PathType Leaf) -and
                (Get-FileHash -LiteralPath $destination -Algorithm SHA256).Hash -ne
                (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash) {
                throw ($text.LoaderPartial -f $destination)
            }
        }
        Wait-OpenRaceAppsClosed $RaceHub $SimHub
        foreach ($file in $files) {
            $destination = Join-Path $RaceHubDirectory $file.FullName.Substring($stage.Length + 1)
            if (-not (Test-Path -LiteralPath $destination -PathType Leaf)) {
                Copy-OpenRaceFile $file.FullName $destination
            }
        }
        Write-OpenRaceStatus $text.LoaderInstalled Success
    } finally {
        Remove-Item -LiteralPath $work -Recurse -Force
    }
}

function Install-OpenRaceFiles {
    param([string]$RaceHub, [string]$SimHub)

    $raceFolder = Split-Path -Parent $RaceHub
    $simFolder = Split-Path -Parent $SimHub
    Wait-OpenRaceAppsClosed $RaceHub $SimHub
    Initialize-BepInEx $raceFolder $RaceHub $SimHub
    Wait-OpenRaceAppsClosed $RaceHub $SimHub
    $folders = @{ RaceHub = $raceFolder; SimHub = $simFolder }
    $completed = 0
    try {
        foreach ($dll in $dlls) {
            $name = Split-Path -Leaf $dll.File
            Write-Progress -Activity $text.DllProgress -Status "$($completed + 1)/$($dlls.Count)  $name" `
                -PercentComplete ([int](100 * $completed / $dlls.Count))
            $target = $folders[$dll.App]
            Install-OpenRaceDll (Join-Path $package "$($dll.App)/$($dll.File)") (Join-Path $target $dll.File) $target
            $completed++
        }
    } finally {
        Write-Progress -Activity $text.DllProgress -Completed
    }
}

function Show-SimHubSetup {
    $instructions = if ($Language -eq 'en') {
        @{
            Features = @'
    In SimHub, open Add/remove features and enable ATSR-Hub EVO and
    OpenRace Asetek. Turn on Show in left main menu for OpenRace Asetek.
'@
            WheelLayout = @"
    In ATSR-Hub EVO, open Device Hub. Import this file as a Universal Wheel Profile:

    $presetFolder\Forte Formula Pro.atsrdevice

    Each rotary starts as a simple encoder. Its four physical LEDs share one
    RGB zone, including in position mode in RaceHub. To let RaceHub control a
    rotary's lighting, set the corresponding AuxLedIndices entry to -1.
    The last three entries are left, right and bottom.
"@
            Presets = @'
    • In Device Hub → Effect Customization, use Import Preset in Preset Manager
      to import Forte Formula Pro.atsreffects. Make it the global default or
      assign it to your current game or car.
    • In Device Hub → Custom Theme(s), import Forte Formula Pro.atsrcustom.
      Assign it to a Custom Theme slot and activate that slot in Color Themes.

    Both presets are in the ATSR folder. Keep your existing effects and theme
    if they are already set up the way you want.
'@
            LedTest = @'
    Open OpenRace Asetek from the sidebar. You can set Language to English
    in the top-right corner of that page. Under Wheel ATSR layout, select
    the name you gave the profile in Device Hub. Click Apply and verify
    the same name appears under Active ATSR layout.
    If test mode is on, see «Prima prova» in the README to restore the ATSR source.

    To test a physical LED, assign Pit Limiter to one button in the ATSR editor.
    In iRacing, use a car with a pit limiter and watch the button LED as you
    switch the limiter on and off.
'@
            Display = @'
    In SimHub, add or enable Asetek RaceHub LEDs and display, then choose
    a dashboard for the wheel. In ATSR Device Hub, create a Universal DDU
    profile and export its LED profile. Import that file on the Asetek
    device's LEDs tab.

    For the OpenRace preview, choose the same DDU layout in
    RPM and flag ATSR layout (preview only) and click Apply.
'@
        }
    } else {
        @{
            Features = @'
    In SimHub apri Add/remove features e abilita ATSR-Hub EVO e
    OpenRace Asetek. Per OpenRace Asetek attiva Show in left main menu.
'@
            WheelLayout = @"
    In ATSR-Hub EVO apri Device Hub. Importa come Universal Wheel Profile:

    $presetFolder\Forte Formula Pro.atsrdevice

    Ogni rotary nasce come encoder semplice. I suoi quattro LED fisici
    condividono una zona RGB, anche in modalità a posizioni in RaceHub.
    Per lasciare l’illuminazione a RaceHub, usa -1 nella relativa voce di
    AuxLedIndices. Gli ultimi tre valori sono sinistro, destro e inferiore.
"@
            Presets = @'
    • In Device Hub → Effect Customization, usa Import Preset nel Preset
      Manager per importare Forte Formula Pro.atsreffects. Impostalo come
      predefinito globale oppure assegnalo al gioco o all’auto in uso.
    • In Device Hub → Custom Theme(s), importa Forte Formula Pro.atsrcustom.
      Assegnalo a uno slot Custom Theme e attiva lo stesso slot in Color Themes.

    I due preset sono nella cartella ATSR. Se hai già gli effetti o il tema
    desiderati, mantienili.
'@
            LedTest = @'
    Apri OpenRace Asetek dalla barra laterale. Se serve, seleziona Italiano
    nel menu Lingua in alto a destra. In Layout ATSR del volante scegli il nome
    assegnato al profilo nel Device Hub. Premi Applica e verifica che lo stesso
    nome compaia in Layout ATSR in lettura. Se compare la modalità test, segui
    la sezione Prima prova del README per tornare alla sorgente ATSR.

    Per provare un LED fisico, assegna Pit Limiter a un singolo pulsante
    nell’editor ATSR. In iRacing usa un’auto con limitatore e controlla il LED
    del pulsante quando lo attivi e lo disattivi.
'@
            Display = @'
    In SimHub aggiungi o abilita Asetek RaceHub LEDs and display e scegli
    la dashboard per lo schermo del volante. Nel Device Hub crea un profilo
    ATSR Universal DDU, esporta il suo profilo LED e importalo nella scheda
    LEDs del dispositivo Asetek.

    Per l’anteprima in OpenRace, scegli lo stesso layout DDU in
    Layout ATSR RPM e bandiere (solo anteprima) e premi Applica.
'@
        }
    }

    Show-OpenRacePage 5 $text.SimHubSetup $text.Features
    Write-Host $instructions.Features
    Confirm-OpenRaceStep $text.FeaturesPrompt

    Show-OpenRacePage 5 $text.SimHubSetup $text.WheelLayout
    Write-Host $instructions.WheelLayout
    Confirm-OpenRaceStep $text.LayoutPrompt

    Show-OpenRacePage 5 $text.SimHubSetup $text.Presets
    Write-Host $instructions.Presets
    [void](Read-Host $text.PresetsPrompt)

    Show-OpenRacePage 5 $text.SimHubSetup $text.LedTest
    Write-Host $instructions.LedTest
    Confirm-OpenRaceStep $text.LedPrompt

    Show-OpenRacePage 5 $text.SimHubSetup $text.Display
    Write-Host $instructions.Display
    [void](Read-Host $text.Continue)
}

if (-not $ElevatedForSid) { $Language = Select-OpenRaceLanguage }
$text = Get-OpenRaceMessages $Language

try {
    if ($ElevatedForSid) {
        Show-OpenRacePage 3 $text.CopyFiles
    } else {
        Show-OpenRacePage 1 $text.Prerequisites
    }
    if ($env:OS -ne 'Windows_NT' -or $PSVersionTable.PSEdition -ne 'Desktop' -or
        -not [Environment]::Is64BitProcess) {
        throw $text.WindowsRequired
    }
    $identity = Get-SimulatorIdentity -Language $Language
    $principal = [Security.Principal.WindowsPrincipal]::new($identity)
    $isElevated = $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
    Assert-OpenRacePackage

    if ($ElevatedForSid) {
        if (-not $isElevated -or $identity.User.Value -ne $ElevatedForSid) {
            throw $text.SameAccount
        }
        $mutex = [Threading.Mutex]::new($false, 'Global\OpenRaceInstaller')
        $locked = $false
        try {
            try {
                $locked = $mutex.WaitOne(0)
            } catch [Threading.AbandonedMutexException] {
                $locked = $true
            }
            if (-not $locked) { throw $text.Busy }
            $raceExe = @(Resolve-ApplicationPath 'RaceHub' @($RaceHubPath))
            $simExe = @(Resolve-ApplicationPath 'SimHub' @($SimHubPath))
            if ($raceExe.Count -ne 1 -or $simExe.Count -ne 1) {
                throw $text.PathsChanged
            }
            Install-OpenRaceFiles $raceExe[0] $simExe[0]
            Show-OpenRacePage 4 $text.Startup
            & $startupScript -RaceHubExecutable $raceExe[0] -Language $Language
        } finally {
            if ($locked) { $mutex.ReleaseMutex() }
            $mutex.Dispose()
        }
        exit 0
    }

    if ($isElevated) {
        throw $text.NormalConsole
    }

    $running = @(Get-OpenRaceProcesses '' '')
    $raceCandidates = if ($RaceHubPath) { @($RaceHubPath) } else {
        @($running | Where-Object ProcessName -Like 'RaceHub*' | ForEach-Object Path) + @(Get-RaceHubDefaultDirectory)
    }
    $simCandidates = if ($SimHubPath) { @($SimHubPath) } else {
        @($running | Where-Object ProcessName -Like 'SimHub*' | ForEach-Object Path) +
        @(@(${env:ProgramFiles(x86)}, $env:ProgramFiles, $env:ProgramW6432) | Where-Object { $_ } |
            ForEach-Object { Join-Path $_ 'SimHub' })
    }
    $raceExe = Select-ApplicationPath 'RaceHub' $raceCandidates
    $simExe = Select-ApplicationPath 'SimHub' $simCandidates
    $atsr = Join-Path (Split-Path -Parent $simExe) 'ATSR_Hub_EVO.dll'
    if (-not (Test-Path -LiteralPath $atsr -PathType Leaf)) {
        throw ($text.AtsrMissing -f $atsr)
    }

    Show-OpenRacePage 1 $text.Prerequisites
    Write-OpenRaceStatus "$($text.RaceHubFound)`n$raceExe" Success
    Write-OpenRaceStatus "$($text.SimHubFound)`n$simExe" Success
    Write-OpenRaceStatus "$($text.AtsrFound)`n$atsr" Success
    [void](Read-Host $text.Continue)

    Show-OpenRacePage 2 $text.RaceHubSetup $text.WheelCheck
    if (-not (Get-Process -Name ([IO.Path]::GetFileNameWithoutExtension($raceExe)) -ErrorAction SilentlyContinue)) {
        Write-OpenRaceStatus $text.OpenRaceHub
    }
    Confirm-OpenRaceStep $text.WheelPrompt

    Show-OpenRacePage 2 $text.RaceHubSetup $text.DisableStartup
    Confirm-OpenRaceStep $text.StartupPrompt

    Show-OpenRacePage 2 $text.RaceHubSetup $text.CloseApps
    Write-OpenRaceStatus $text.CloseInstruction
    Wait-OpenRaceAppsClosed $raceExe $simExe -Preparation

    Show-OpenRacePage 2 $text.RaceHubSetup $text.Elevation
    Write-OpenRaceStatus $text.AppsClosed Success
    Write-OpenRaceStatus ($text.UacPrompt -f $identity.Name)
    $pathsAndSid = ConvertTo-Json -InputObject @($PSCommandPath, $raceExe, $simExe, $identity.User.Value, $Language) -Compress
    $payload = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($pathsAndSid))
    $command = @'
$launch = ConvertFrom-Json ([Text.Encoding]::Unicode.GetString([Convert]::FromBase64String('{0}')))
& $launch[0] -RaceHubPath $launch[1] -SimHubPath $launch[2] -ElevatedForSid $launch[3] -Language $launch[4]
'@
    $command = $command -f $payload
    $encoded = [Convert]::ToBase64String([Text.Encoding]::Unicode.GetBytes($command))
    $worker = Start-Process -FilePath (Join-Path $PSHOME 'powershell.exe') -Verb RunAs -Wait -PassThru `
        -ArgumentList "-NoProfile -ExecutionPolicy RemoteSigned -EncodedCommand $encoded"
    if ($worker.ExitCode -ne 0) { throw $text.WorkerStopped }

    Show-OpenRacePage 5 $text.SimHubSetup $text.LaunchCheck
    $doorstopConfig = Join-Path (Split-Path -Parent $raceExe) 'doorstop_config.ini'
    if (Select-String -LiteralPath $doorstopConfig -Pattern '^\s*enabled\s*=\s*false\b' -Quiet) {
        Write-OpenRaceStatus $text.DoorstopDisabled Warning
    }
    Confirm-OpenRaceStep $text.TrialPrompt
    if (-not (Get-Process -Name ([IO.Path]::GetFileNameWithoutExtension($simExe)) -ErrorAction SilentlyContinue)) {
        Start-Process -FilePath $simExe -WorkingDirectory (Split-Path -Parent $simExe)
    }
    Show-SimHubSetup
    Show-OpenRaceCompletion
} catch {
    Write-Host ''
    Write-OpenRaceStatus $_.Exception.Message Error
    if ($ElevatedForSid) { [void](Read-Host $text.ReturnPrompt) }
    exit 1
}
