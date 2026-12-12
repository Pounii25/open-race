# OpenRace Button LEDs

OpenRace controlla **17 zone RGB del Forte Formula Pro**. Hai dieci pulsanti, quattro lati dei due switch e tre rotary. Ogni rotary appare in ATSR come una zona RGB e riceve lo stesso colore sui suoi quattro LED fisici. Il plugin SimHub legge i colori dell'editor di ATSR-Hub EVO e li passa al bridge RaceHub, che li inserisce nei dati già diretti al volante. Il dispositivo Asetek ufficiale gestisce dashboard, RPM e bandiere.

La versione **0.1.3** è stata provata su Windows con RaceHub 4.5.2, Forte Formula Pro e iRacing. Il volante è stato riconosciuto, il test del pulsante blu è riuscito e gli effetti telemetrici hanno funzionato nella prova dell'utente. Il plugin è stato compilato contro SimHub 9.13.11. Il layout è stato preparato per ATSR-Hub EVO 2.4.0.

## Installazione rapida su Windows

Prima di iniziare, installa RaceHub 4.5.2, SimHub e ATSR-Hub EVO ed estrai lo ZIP OpenRace.

1. **Trova RaceHub.** Da Gestione attività usa **Apri percorso file** sul processo RaceHub. Cerca la cartella che contiene `UnityPlayer.dll`, in genere `Build`. Chiudi RaceHub anche dall'area di notifica e chiudi SimHub.
2. **Installa il bridge.** In quella cartella estrai **BepInEx 5.4.23.6 Windows x64** se manca. `winhttp.dll` e `doorstop_config.ini` vanno accanto a `UnityPlayer.dll`. Poi copia il contenuto della cartella `RaceHub` dello ZIP OpenRace nella stessa cartella, così le due DLL finiscono in `BepInEx/patchers` e `BepInEx/plugins`. [Download BepInEx](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6)
3. **Installa il plugin SimHub.** Copia `SimHub/OpenRace.SimHub.dll` accanto a `SimHub.exe`. Avvia RaceHub e SimHub, poi abilita **OpenRace Button LEDs** in **Add/remove features**.
4. **Configura ATSR-Hub EVO.** Nel Device Hub apri la configurazione di un volante universale e importa `ATSR/Forte Formula Pro.atsrdevice`. Quando il Device Hub ti chiede il nome, inserisci `Forte Formula Pro`, poi seleziona il layout e assegna gli effetti nell'editor. In iRacing puoi provare **Pit Limiter** su un singolo pulsante di un'auto dotata di limitatore.

Se hai già fatto il test del pulsante blu, chiudi SimHub, rimetti `"TestButton": 0` in `PluginsData/Common/OpenRace.SimHub.json` e riavvia SimHub per usare i colori di ATSR.

**Aggiornamento da una versione precedente.** Chiudi RaceHub e SimHub e sostituisci tutte e tre le DLL OpenRace. Importa il preset aggiornato. Se mantieni un layout alternativo con un nome simile, imposta `AtsrDevice` al nome esatto del layout da usare. Per abilitare switch e rotary in una configurazione esistente, aggiungi `"AuxLedIndices": [10, 11, 12, 13, 14, 15, 16]` al file `PluginsData/Common/OpenRace.SimHub.json`. Se durante il ripristino avevi disattivato Doorstop, rimetti `enabled = true` nella sezione `[General]` di `doorstop_config.ini`.

## Avvio automatico di RaceHub con privilegi elevati

Su Windows 11 con RaceHub 4.5.2 abbiamo verificato un caso in cui, dopo il login, RaceHub riconosceva il Forte Formula Pro ma i LED dei pulsanti continuavano a seguire gli effetti di RaceHub. Sullo stesso `Build\RaceHub™.exe`, il doppio clic riproduceva il problema e **Esegui come amministratore** ripristinava gli effetti ATSR. L'opzione **Avvia con Windows** lancia l'eseguibile diretto. Il collegamento che passa per `RaceHubElevater.exe` richiede invece l'elevazione tramite UAC.

L'attività pianificata riproduce l'avvio elevato al login dell'utente ed è stata verificata dopo un riavvio del PC. UAC resta attivo. [Privilegi delle attività pianificate](https://learn.microsoft.com/en-us/powershell/module/scheduledtasks/new-scheduledtaskprincipal)

1. In RaceHub disattiva **Avvia con Windows** per evitare un doppio avvio. Puoi usare **Avvia minimizzato**. Chiudi RaceHub anche dall'area di notifica.
2. Salva lo [script PowerShell per l'avvio elevato](scripts/Set-RaceHubElevatedStartup.ps1) sul PC. Apri **Windows PowerShell come amministratore** con lo stesso account che usi per il simulatore e spostati nella cartella in cui hai salvato lo script.
3. Esegui lo script per registrare l'attività e avviare subito RaceHub per una prova.

   ```powershell
   Unblock-File -LiteralPath .\Set-RaceHubElevatedStartup.ps1
   powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Set-RaceHubElevatedStartup.ps1
   ```

4. Verifica gli effetti ATSR sui pulsanti. Dopo il prossimo riavvio, verifica che funzionino anche con RaceHub avviato al login.

Se RaceHub è installato in un percorso personalizzato, aggiungi `-RaceHubExecutable 'D:\percorso\Build\RaceHub™.exe'` al comando di installazione. Per rimuovere l'attività, esegui lo stesso comando con `-Remove` e riattiva **Avvia con Windows** in RaceHub se vuoi ripristinare l'avvio integrato.

Se hai usato una build diagnostica temporanea, a RaceHub chiuso ripristina le due DLL RaceHub della distribuzione 0.1.3. Tieni eventuali copie di backup fuori da `BepInEx` e rimetti `AppendLog = false` nella sezione `[Logging.Disk]` di `BepInEx/config/BepInEx.cfg`.

## Ripristino del rilevamento del volante

1. Chiudi RaceHub anche dall'icona nell'area di notifica. Verifica in Gestione attività che il processo Unity sia terminato.
2. Nella cartella di `UnityPlayer.dll`, sposta `BepInEx/patchers/OpenRace.RaceHub.Preloader.dll` e `BepInEx/plugins/OpenRace.RaceHub.dll` in una cartella di backup fuori da `BepInEx`.
3. Riapri RaceHub dal collegamento abituale e verifica se ricompare il volante.
4. Se il volante è ancora assente, chiudi di nuovo RaceHub e imposta `enabled = false` nella sezione `[General]` di `doorstop_config.ini`, accanto a `UnityPlayer.dll`. Riapri RaceHub per provare l'avvio con BepInEx disattivato. Questa prova interviene solo sui file del loader e del bridge.

I log interni di RaceHub si trovano in `%USERPROFILE%\AppData\LocalLow\Asetek SimSports\RaceHub™\RaceHub Logs`. Nella cartella superiore, `Player-prev.log` può contenere l'output dell'avvio precedente.

Nella 0.1.2 RaceHub rilevava il volante via HID e lo scartava quando il serializzatore XML falliva in `Assembly.GetName()`. La 0.1.3 usa temporaneamente una cartella di lavoro ASCII durante il caricamento da memoria e poi ripristina il percorso originale. [Difetto documentato da Mono](https://github.com/mono/mono/issues/20968#issuecomment-1014326333)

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

Il log `BepInEx/LogOutput.log` mostra se il bridge è caricato e quali pulsanti ha trovato. Cerca `OpenRace` nel log di SimHub per verificare il nome del layout letto. Se ci sono più layout col nome Forte Formula Pro, oppure usi un nome diverso, imposta `AtsrDevice` al nome esatto riportato nel log.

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

I test verificano il collegamento UDP locale in entrambe le direzioni, i pacchetti della versione precedente, la composizione dei livelli ATSR, la scelta dei colori per stato e la scadenza degli override. Il test del preloader controlla nella DLL di RaceHub il punto d'invio dei LED e quello di ricezione dello stato del volante, quindi esegue le callback in un assembly di prova. Il layout deriva dal prefab Forte Formula Pro incluso in RaceHub 4.5.2.
