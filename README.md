# OpenRace Asetek

OpenRace controlla **17 zone RGB del Forte Formula Pro**. Hai dieci pulsanti, quattro lati dei due switch e tre rotary. Ogni rotary appare in ATSR come una zona RGB e riceve lo stesso colore sui suoi quattro LED fisici. Il plugin SimHub legge i colori dell'editor di ATSR-Hub EVO e li passa al bridge RaceHub, che li inserisce nei dati già diretti al volante. Il dispositivo Asetek ufficiale gestisce dashboard, RPM e bandiere.

La versione **0.1.3** è stata provata su Windows con RaceHub 4.5.2, Forte Formula Pro e iRacing. Il volante è stato riconosciuto, il test del pulsante blu è riuscito e gli effetti telemetrici hanno funzionato nella prova dell'utente. Il plugin è stato compilato contro SimHub 9.13.11. Il layout è stato preparato per ATSR-Hub EVO 2.4.0.

## Installazione su Windows

Usa il pacchetto compilato **OpenRace-Windows.zip**. Se hai il sorgente, genera lo ZIP seguendo [Build e verifica offline](#build-e-verifica-offline). Lo ZIP dei sorgenti da solo non contiene le DLL. Estrai l'intero pacchetto in una cartella locale. Al suo interno trovi questi file.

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

Servono **Windows x64**, **RaceHub 4.5.2** nella build verificata dal bridge, **SimHub** e **ATSR-Hub EVO** installato nella stessa cartella di SimHub. Il pacchetto contiene i preset per ATSR-Hub EVO 2.4.0. Collega il **Forte Formula Pro**. Se manca BepInEx, serve una connessione a GitHub per scaricare la distribuzione verificata 5.4.23.6 Windows x64. [ATSR-Hub EVO](https://github.com/ATSR-Alex/ATSR-Hub-EVO/releases/tag/v2.4.0) · [BepInEx](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6)

Apri **Windows PowerShell** a 64 bit nella sessione del simulatore, con i privilegi normali. Spostati nella cartella estratta. Se hai scaricato il pacchetto da una fonte attendibile, sblocca gli script ed esegui l'installer.

```powershell
Get-ChildItem -File -Filter *.ps1 | Unblock-File
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Install-OpenRace.ps1
```

La prima schermata chiede la lingua dell'installer. Scegli **1** per l'italiano o **2** per l'inglese. La scelta vale anche per le schermate nella finestra elevata. Ai passaggi che richiedono conferma, premi **Invio** per accettare oppure digita **N** e premi **Invio** per interrompere. Durante le fasi 3 e 4 segui la finestra elevata, poi torna alla finestra iniziale per configurare SimHub.

L'installer cerca RaceHub e SimHub nei processi in esecuzione e nelle cartelle standard. Se necessario, chiede la cartella o l'eseguibile. Puoi anche passarli con `-RaceHubPath 'D:\Asetek\RaceHub'` e `-SimHubPath 'D:\SimHub'`.

1. Con RaceHub aperto verifica che mostri **Forte Formula Pro**. In **Impostazioni** disattiva **Avvia con Windows** e conferma nell'installer. **Avvia minimizzato** è facoltativo.
2. Chiudi RaceHub anche dall'area di notifica, chiudi SimHub e conferma. L'installer ricontrolla i processi prima di copiare.
3. Conferma UAC con **lo stesso account Windows del simulatore**, che deve poter ottenere privilegi di amministratore. La fase elevata installa BepInEx se serve, copia le tre DLL e conserva la configurazione di BepInEx e `PluginsData/Common/OpenRace.SimHub.json`. Le DLL sostituite vengono salvate in `OpenRace-backups` nella cartella di ciascuna applicazione, fuori da `BepInEx`.
4. L'installer controlla l'attività di avvio elevato per l'utente corrente. Riusa quella corretta, crea quella mancante o mostra le differenze e chiede conferma per aggiornarla. Avvia RaceHub per una prova. Controlla che il volante sia ancora riconosciuto. L'installer apre SimHub e guida i passaggi seguenti.

Puoi rilanciare lo stesso comando dopo un'interruzione o un aggiornamento. I file già installati vengono riconosciuti e puoi confermare le scelte già fatte nelle applicazioni. Per abilitare switch e rotary in una configurazione precedente che non contiene la mappatura ausiliaria, a SimHub chiuso aggiungi `"AuxLedIndices": [10, 11, 12, 13, 14, 15, 16]` a `PluginsData/Common/OpenRace.SimHub.json`. Se durante il ripristino avevi disattivato Doorstop, rimetti `enabled = true` nella sezione `[General]` di `doorstop_config.ini` a RaceHub chiuso.

## Configurazione guidata in SimHub

1. In **Add/remove features** abilita **ATSR-Hub EVO** e **OpenRace Asetek**. Per OpenRace attiva **Show in left main menu**.
2. In **ATSR-Hub EVO → Device Hub** importa `ATSR/Forte Formula Pro.atsrdevice` come **Universal Wheel Profile**.

   Nel preset ogni rotary nasce come encoder semplice, con **una zona RGB condivisa dai quattro LED fisici**. Se imposti una modalità a posizioni in RaceHub, rimane una zona per manopola. Per lasciare l'illuminazione di un rotary a RaceHub, imposta `-1` nella relativa voce di `AuxLedIndices`. Le ultime tre voci sono rotary sinistro, destro e inferiore.

3. **Preset di effetti facoltativo.** Nella pagina del volante in **Device Hub**, apri **Effect Customization** e usa **Import Preset** nel **Preset Manager** per importare `Forte Formula Pro.atsreffects`. Impostalo come predefinito globale oppure assegnalo al gioco o all'auto in uso.
4. **Tema di colori facoltativo.** Nella scheda **Custom Theme(s)** del volante, usa **Import Preset** per importare `Forte Formula Pro.atsrcustom`. Assegnalo a uno slot **Custom Theme** e seleziona lo stesso slot nella pagina **Color Themes**. [Guida alle schermate ATSR](https://storage.googleapis.com/vrs-media/assets/files/ATSR-Hub-EVO_R295-Setup.pdf#page=9)
5. Apri **OpenRace Asetek**. In **Layout ATSR del volante**, seleziona il nome assegnato al profilo nel **Device Hub**. Premi **Applica** e verifica che **Layout ATSR in lettura** mostri lo stesso nome. Per provare un LED fisico assegna **Pit Limiter** a un singolo pulsante nell'editor ATSR. In iRacing usa un'auto dotata di limitatore e controlla che il LED del pulsante cambi quando lo attivi e lo disattivi.

### Display, RPM e bandiere fisici (facoltativo)

In **Devices** di SimHub aggiungi o abilita **Asetek RaceHub LEDs and display** e scegli la dashboard per il volante. Nel **Device Hub** ATSR usa un profilo **Universal DDU**, esporta il suo profilo LED e importalo nella scheda **LEDs** del dispositivo Asetek. L'utente ha verificato questa combinazione con il Forte Formula Pro. In OpenRace, **Layout ATSR RPM e bandiere (solo anteprima)** controlla l'anteprima. Puoi scegliere lì lo stesso layout DDU e premere **Applica**.

## Selezionare i layout ATSR in SimHub

1. Apri **OpenRace Asetek** e imposta **Layout ATSR del volante** sotto l'anteprima. Questa scelta determina i colori e gli effetti di pulsanti, switch e rotary che OpenRace invia al volante fisico tramite RaceHub. Gli stessi colori alimentano l'anteprima di questa pagina. **Automatico** usa il Forte Formula Pro quando c'è un solo nome corrispondente.
2. Usa **Layout ATSR RPM e bandiere (solo anteprima)** per scegliere dal Device Hub il layout da mostrare nell'anteprima di questa pagina. Il dispositivo Asetek ufficiale in SimHub gestisce i LED fisici di RPM e bandiere. L'anteprima attende 21 LED in ordine da sinistra a destra, con 3 bandiere, 15 RPM e 3 bandiere. Con una sorgente da 15 LED mostra solo gli RPM. Puoi anche scegliere **Disattivato**.
3. Premi **Applica**. OpenRace salva le scelte in `AtsrDevice` e `RpmPreviewDevice` nel file `PluginsData/Common/OpenRace.SimHub.json`, preserva le mappature e applica le modifiche con SimHub e RaceHub in esecuzione.

La pagina mostra quali sorgenti sono in lettura. Se una è indisponibile, verifica che ATSR-Hub EVO esponga il layout scelto. Durante il test LED, l'anteprima mostra il colore inviato alla zona di prova. Per configurare colori, effetti e profili, usa l'editor di **ATSR-Hub EVO**. Le mappature OpenRace devono corrispondere all'ordine dei LED del layout del volante.

Il selettore **Lingua** in alto a destra cambia subito il testo della pagina tra italiano e inglese. La preferenza viene salvata in `PageLanguage` nello stesso file JSON.

L'immagine frontale del Forte Formula Pro proviene da RaceHub 4.5.2, Asetek SimSports.

## Avvio automatico di RaceHub con privilegi elevati

Su Windows 11 con RaceHub 4.5.2 abbiamo verificato un caso in cui, dopo il login, RaceHub riconosceva il Forte Formula Pro ma i LED dei pulsanti continuavano a seguire gli effetti di RaceHub. Sullo stesso `Build\RaceHub™.exe`, il doppio clic riproduceva il problema e **Esegui come amministratore** ripristinava gli effetti ATSR. L'opzione **Avvia con Windows** lancia l'eseguibile diretto. Il collegamento che passa per `RaceHubElevater.exe` richiede invece l'elevazione tramite UAC.

L'attività pianificata riproduce l'avvio elevato al login dell'utente ed è stata verificata dopo un riavvio del PC. UAC resta attivo. [Privilegi delle attività pianificate](https://learn.microsoft.com/en-us/powershell/module/scheduledtasks/new-scheduledtaskprincipal)

L'installer configura già l'attività. Per rimuoverla apri **Windows PowerShell come amministratore** nella sessione dello stesso account del simulatore e, dalla cartella estratta, esegui:

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Set-RaceHubElevatedStartup.ps1 -Remove
```

Dopo la rimozione puoi riattivare **Avvia con Windows** in RaceHub. Per configurare o riparare soltanto l'attività, disattiva di nuovo **Avvia con Windows** dalle impostazioni di RaceHub, chiudi l'app anche dall'area di notifica ed esegui lo stesso comando senza `-Remove`. Se l'installazione è in un percorso personalizzato, aggiungi `-RaceHubExecutable 'D:\percorso\Build\RaceHub™.exe'`. Dopo il prossimo accesso a Windows, verifica che RaceHub parta e che gli effetti ATSR funzionino sui pulsanti.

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
