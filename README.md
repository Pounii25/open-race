# OpenRace Asetek

Asetek dice che puoi usare Simhub solamente per i led RPM e bandiere, io ho detto NO!
OpenRace controlla **17 zone RGB del Forte Formula Pro**. Hai dieci pulsanti, quattro lati dei due switch e tre rotary. Ogni rotary appare in ATSR come una zona RGB e riceve lo stesso colore sui suoi quattro LED fisici. Il plugin SimHub legge i colori dell'editor di ATSR-Hub EVO e li passa al bridge RaceHub, che li inserisce nei dati già diretti al volante. Il dispositivo Asetek ufficiale gestisce dashboard, RPM e bandiere.

## Avvio automatico di RaceHub con privilegi elevati

Su Windows 11 con RaceHub 4.5.2 abbiamo verificato un caso in cui, dopo il login, RaceHub riconosceva il Forte Formula Pro ma i LED dei pulsanti continuavano a seguire gli effetti di RaceHub. Sullo stesso `Build\RaceHub™.exe`, il doppio clic riproduceva il problema e **Esegui come amministratore** ripristinava gli effetti ATSR. L'opzione **Avvia con Windows** lancia l'eseguibile diretto. Il collegamento che passa per `RaceHubElevater.exe` richiede invece l'elevazione tramite UAC.

L'attività pianificata riproduce l'avvio elevato al login dell'utente ed è stata verificata dopo un riavvio del PC. UAC resta attivo. [Privilegi delle attività pianificate](https://learn.microsoft.com/en-us/powershell/module/scheduledtasks/new-scheduledtaskprincipal)

**L'installer configura già l'attività**. Per rimuoverla apri **Windows PowerShell come amministratore** nella sessione dello stesso account del simulatore e, dalla cartella estratta, esegui:

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Set-RaceHubElevatedStartup.ps1 -Remove
```

Dopo la rimozione puoi riattivare **Avvia con Windows** in RaceHub. Per configurare o riparare soltanto l'attività, disattiva di nuovo **Avvia con Windows** dalle impostazioni di RaceHub, chiudi l'app anche dall'area di notifica ed esegui lo stesso comando senza `-Remove`. Se l'installazione è in un percorso personalizzato, aggiungi `-RaceHubExecutable 'D:\percorso\Build\RaceHub™.exe'`. Dopo il prossimo accesso a Windows, verifica che RaceHub parta e che gli effetti ATSR funzionino sui pulsanti.

## Third-party software
This application downloads BepInEx 5.4.23.6 from its official releases.

BepInEx is a separate project, copyright its respective authors,
and is available under the MIT License: [BepInEx](https://github.com/BepInEx/BepInEx/blob/v5.4.23.6/LICENSE)

## Installazione su Windows

Usa il pacchetto compilato **OpenRace-Windows.zip** (se hai il sorgente, genera lo ZIP seguendo [Build e verifica offline](#build-e-verifica-offline)). 

Estrai l'intero pacchetto in una cartella locale. Al suo interno trovi questi file.

```text
Install-OpenRace.ps1
RaceHub.Common.ps1
Set-RaceHubElevatedStartup.ps1
Diagnose-RaceHub.ps1
README.md
RaceHub/BepInEx/patchers/OpenRace.RaceHub.Preloader.dll
RaceHub/BepInEx/plugins/OpenRace.RaceHub.dll
SimHub/OpenRace.SimHub.dll
ATSR/Forte Formula Pro.atsrdevice
ATSR/Forte Formula Pro.atsreffects
ATSR/Forte Formula Pro.atsrcustom
```

Serve **RaceHub 4.5.2**, **SimHub** e **ATSR-Hub EVO**. Il pacchetto contiene i preset per ATSR-Hub EVO 2.4.0. Durante l'installazione verrà scaricato BepInEx 5.4.23.6 Windows x64 da github. [ATSR-Hub EVO](https://github.com/ATSR-Alex/ATSR-Hub-EVO/releases/tag/v2.4.0) · [BepInEx](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6)

Apri **Windows PowerShell** a 64 bit con i privilegi normali. Spostati nella cartella estratta. Se hai scaricato il pacchetto da una fonte attendibile, sblocca gli script ed esegui l'installer.

```powershell
Get-ChildItem -File -Filter *.ps1 | Unblock-File
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Install-OpenRace.ps1
```
## Configurazione guidata in SimHub

1. In **Add/remove features** abilita **OpenRace Asetek** e attiva **Show in left main menu**.
2. In **ATSR-Hub EVO → Device Hub** importa `ATSR/Forte Formula Pro.atsrdevice` come **Universal Wheel Profile**.

   Nel preset ogni rotary nasce come encoder semplice, con **una zona RGB condivisa dai quattro LED fisici**. Se imposti una modalità a posizioni in RaceHub, rimane una zona per manopola. Per lasciare l'illuminazione di un rotary a RaceHub, imposta `-1` nella relativa voce di `AuxLedIndices`. Le ultime tre voci sono rotary sinistro, destro e inferiore.

3. **Preset di effetti facoltativo.** Nella pagina del volante in **Device Hub**, apri **Effect Customization** e usa **Import Preset** nel **Preset Manager** per importare `Forte Formula Pro.atsreffects`. Impostalo come predefinito globale oppure assegnalo al gioco o all'auto in uso.
4. **Tema di colori facoltativo.** Nella scheda **Custom Theme(s)** del volante, usa **Import Preset** per importare `Forte Formula Pro.atsrcustom`. Assegnalo a uno slot **Custom Theme** e seleziona lo stesso slot nella pagina **Color Themes**. [Guida alle schermate ATSR](https://storage.googleapis.com/vrs-media/assets/files/ATSR-Hub-EVO_R295-Setup.pdf#page=9)
5. Apri **OpenRace Asetek**. In **Layout ATSR del volante**, seleziona il nome assegnato al profilo nel **Device Hub**. Premi **Applica** e verifica che **Layout ATSR in lettura** mostri lo stesso nome (nell'immagine vedrai un'anteprima del profilo applicato). Per provare un LED fisico assegna **Pit Limiter** a un singolo pulsante nell'editor ATSR. In iRacing usa un'auto dotata di limitatore e controlla che il LED del pulsante cambi quando lo attivi e lo disattivi.

### Display, RPM e bandiere (facoltativo)

In **Devices** di SimHub aggiungi o abilita **Asetek RaceHub LEDs and display** e scegli la dashboard per il volante. Nel **Device Hub** ATSR usa un profilo **Universal DDU**, esporta il suo profilo LED e importalo nella scheda **LEDs** del dispositivo Asetek. In OpenRace, **Layout ATSR RPM e bandiere (solo anteprima)** controlla l'anteprima in quella schermata. Puoi scegliere lì lo stesso layout DDU e premere **Applica**. L'immagine frontale del Forte Formula Pro proviene da RaceHub 4.5.2, Asetek SimSports.

## Diagnostica di RaceHub

Con RaceHub aperto, da PowerShell nella cartella estratta esegui:

```powershell
.\Diagnose-RaceHub.ps1
```

Puoi anche indicare il percorso dell'installazione o dell'eseguibile se Windows non mostra il percorso del processo:

```powershell
.\Diagnose-RaceHub.ps1 -RaceHubDirectory 'C:\percorso\di\RaceHub'
```

Lo script legge il percorso del processo, l'impronta SHA-256 della DLL di RaceHub, la presenza dei file di BepInEx e le ultime righe dei log. Puoi usare gli stessi riferimenti per un controllo manuale:

- Se mancano sia `BepInEx/LogOutput.log` sia `BepInEx/config/BepInEx.cfg`, verifica che i file del loader siano accanto a `UnityPlayer.dll`. Un eventuale `preloader_*.log` nella cartella Unity contiene gli errori di avvio del loader. [Diagnostica ufficiale BepInEx](https://docs.bepinex.dev/articles/user_guide/troubleshooting.html)
- Se il log riporta `Skipping ... because of process filters` o `HarmonyException` da OpenRace, controlla che entrambe le DLL RaceHub del nuovo ZIP siano presenti. Il log della 0.2.0 mostra `Loading [OpenRace Button LEDs 0.2.0]`.
- Se il log riporta `OpenRace could not verify the loaded RaceHub assembly metadata`, conserva il log e segui la procedura di ripristino.
- Se il log riporta `OpenRace LED hook is missing`, controlla la voce `BepInEx/patchers/OpenRace.RaceHub.Preloader.dll` e cerca eventuali errori prima di `Chainloader started`.
- Se il log riporta `Found SHA-256` oppure lo script indica `different build`, annota l'impronta riportata. Il bridge abilita il controllo solo per la build RaceHub 4.5.2 che è stata verificata.

## Prima prova

1. Dopo il primo avvio, chiudi SimHub. In `PluginsData/Common/OpenRace.SimHub.json` imposta `"TestButton": 1` e conserva `"TestColor": "#004080"`.
2. Riavvia SimHub con RaceHub aperto e il volante collegato. Avvia una sessione iRacing per produrre dati di gioco. Il pulsante sinistro più in alto dovrebbe diventare blu mentre dashboard, RPM e bandiere continuano a funzionare. Il log di RaceHub dovrebbe mostrare `OpenRace applied its first LED frame to RaceHub's output`.
3. Chiudi SimHub e verifica che il pulsante torni al colore gestito da RaceHub. Il bridge rilascia il controllo al primo invio utile e comunque il frame scade dopo mezzo secondo.
4. Rimetti `"TestButton": 0` e riavvia SimHub. Configura un effetto riconoscibile sul primo pulsante in ATSR e verifica il LED al variare della telemetria.

Il log `BepInEx/LogOutput.log` mostra se il bridge è caricato e quali pulsanti ha trovato. Per verificare la sorgente LED, apri **OpenRace Asetek** o cerca `OpenRace` nel log di SimHub per vedere il risultato della ricerca dei layout.

`ButtonLedIndices` elenca un indice ATSR per ciascuno dei dieci pulsanti. Il layout fornito usa gli indici ATSR 0–4 a sinistra e 5–9 a destra, ordinati dall'alto verso il basso. `AuxLedIndices` mappa le altre sette zone. Se riusi un tuo layout con un ordine diverso, cambia i valori. `-1` lascia la zona a RaceHub.

| `TestButton` | Zona | Indice ATSR del preset |
|---|---|---|
| 11 | Switch sinistro, lato interno | 10 |
| 12 | Switch sinistro, lato esterno | 11 |
| 13 | Switch destro, lato interno | 12 |
| 14 | Switch destro, lato esterno | 13 |
| 15 | Rotary sinistro | 14 |
| 16 | Rotary destro | 15 |
| 17 | Rotary inferiore | 16 |

Prova i valori 11, 12 e 15 singolarmente per verificare i due lati dello switch sinistro e il rotary sinistro. Rimetti poi `TestButton` a 0 e usa l'editor ATSR per colori ed effetti telemetrici.

## Colori legati ai comandi

Per un rotary in modalità **Incremental**, assegna i due input di rotazione nell'editor ATSR se vuoi un effetto allo scatto. Puoi usare gli effetti legati al valore del simulatore per mostrare, ad esempio, il livello del TC quando il gioco lo espone.

Il plugin legge lo stato degli switch da RaceHub e la posizione assoluta dei rotary dai dati del volante elaborati da RaceHub. Puoi aggiungere le seguenti voci al file JSON di SimHub per dare precedenza a un colore quando il lato dello switch è attivo o la manopola è nella posizione scelta.

```json
{
  "SwitchActiveColors": ["#004080", "#b06000", null, null],
  "RotaryPositionColors": [
    ["#004080", "#008040", null, null, null, null, null, null, null, null, null, null],
    null,
    null
  ]
}
```

- `SwitchActiveColors` segue l'ordine degli slot 11–14. In **Push Button** segue la pressione, in **Latched Button** lo stato che RaceHub riceve dal volante.
- `RotaryPositionColors` contiene una riga per il rotary sinistro, destro e inferiore. Ogni riga contiene 12 colori dalla posizione 1 alla 12. Il colore segue la posizione fisica riportata dal volante in qualsiasi modalità. La corrispondenza in **Incremental** va verificata sulla propria combinazione di firmware e RaceHub.
- `null` delega il colore ad ATSR. Se lo stato del comando è indisponibile o scade, OpenRace torna al colore di ATSR per quella zona.

Nel pannello delle proprietà di SimHub cerca `SimHubPlugin.RotaryLeftPosition` e `SimHubPlugin.RotaryLeftMode` per confrontare ciò che riceve il plugin con la manopola e la modalità di RaceHub. Posizione 0 e modalità -1 indicano uno stato indisponibile. Le posizioni valide sono 1–12. Le modalità 0, 1 e 2 corrispondono a Incremental, Position Based e Position Pulse. Le stesse proprietà esistono per `RotaryRight` e `RotaryBottom`, e puoi cercare `SwitchLeft` o `SwitchRight` per controllare i due lati degli switch.

Per disattivare il prototipo, chiudi i programmi e rimuovi le tre DLL OpenRace dalle rispettive cartelle.

## Build e verifica offline

Servono il .NET SDK 8, le DLL delle installazioni e i file del loader BepInEx indicati sopra.

```powershell
dotnet build src/SimHub/OpenRace.SimHub.csproj -c Release "-p:SimHubDir=C:/Program Files (x86)/SimHub"
dotnet build src/RaceHub.Preloader/OpenRace.RaceHub.Preloader.csproj -c Release "-p:BepInExCoreDir=C:/RaceHub/Build/BepInEx/core"
dotnet build src/RaceHub/OpenRace.RaceHub.csproj -c Release "-p:RaceHubManagedDir=C:/RaceHub/Build/RaceHub™_Data/Managed" "-p:BepInExCoreDir=C:/RaceHub/Build/BepInEx/core"
dotnet run --project tests/OpenRace.Smoke -c Release
dotnet run --project tests/OpenRace.Preloader.Smoke -c Release "-p:BepInExCoreDir=C:/RaceHub/Build/BepInEx/core" -- "C:/RaceHub/Build/RaceHub™_Data/Managed/Assembly-CSharp.dll"
```

Dopo le tre build Release, genera il pacchetto dalla radice del repository:

```powershell
New-Item -ItemType Directory -Force artifacts | Out-Null
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\New-OpenRacePackage.ps1 -OutputPath .\artifacts\OpenRace-Windows.zip
```

Distribuisci lo ZIP generato. Contiene le DLL OpenRace, gli script, il README e i preset. Installa i prerequisiti dalle rispettive distribuzioni.

I test verificano il collegamento UDP locale in entrambe le direzioni, i pacchetti della versione precedente, la composizione dei livelli ATSR, la scelta dei colori per stato e la scadenza degli override. Verificano anche il salvataggio del layout con impostazioni legacy, mappature personalizzate e modalità test. Il test del preloader controlla nella DLL di RaceHub il punto d'invio dei LED e quello di ricezione dello stato del volante, quindi esegue le callback in un assembly di prova. Il layout deriva dal prefab Forte Formula Pro incluso in RaceHub 4.5.2.
