# OpenRace Asetek

<p align="center">
  <img src="docs/media/forte-formula-pro-leds.gif" alt="Forte Formula Pro LEDs in action">
  <img src="docs/media/forte-formula-pro-demo.gif" alt="Forte Formula Pro wheel and dashboard">
</p>

Asetek says you can only use SimHub for the RPM and flag LEDs. I said NO!
OpenRace controls **17 RGB zones on the Forte Formula Pro**. These cover ten buttons, both sides of two switches, and three rotary knobs. Each rotary appears as one RGB zone in ATSR, and all four of its physical LEDs receive the same color. The SimHub plugin reads colors from the ATSR-Hub EVO editor and sends them to the RaceHub bridge, which adds them to the data already being sent to the wheel. The official Asetek device handles the dashboard, RPM LEDs, and flag LEDs.

## Start RaceHub with elevated privileges at sign-in

On Windows 11 with RaceHub 4.5.2, we reproduced a case where RaceHub recognized the Forte Formula Pro after sign-in, but the button LEDs continued to use RaceHub effects. Double-clicking the same `Build\RaceHub™.exe` reproduced the issue. Selecting **Run as administrator** restored the ATSR effects. The **Start with Windows** option launches the executable directly. The shortcut that uses `RaceHubElevater.exe` requests elevation through UAC.

The scheduled task starts RaceHub with elevated privileges when the user signs in. We verified this after restarting the PC. UAC remains enabled. [Scheduled task privileges](https://learn.microsoft.com/en-us/powershell/module/scheduledtasks/new-scheduledtaskprincipal)

**The installer sets up the scheduled task.** To remove it, sign in with the same account you use for your simulator, open **Windows PowerShell as administrator**, and run the following command from the extracted folder.

```powershell
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Set-RaceHubElevatedStartup.ps1 -Remove
```

After removing the task, you can re-enable **Start with Windows** in RaceHub. To set up or repair just the scheduled task, turn off **Start with Windows** again in RaceHub settings, exit the app from the system tray, and run the same command without `-Remove`. For a custom installation path, add `-RaceHubExecutable 'D:\path\to\Build\RaceHub™.exe'`. The next time you sign in to Windows, check that RaceHub starts and that the ATSR effects work on the buttons.

## Third-party software

This application downloads BepInEx 5.4.23.6 from its official releases.

BepInEx is a separate project, copyright its respective authors,
and is available under the MIT License: [BepInEx](https://github.com/BepInEx/BepInEx/blob/v5.4.23.6/LICENSE)

## Installation on Windows

Use the prebuilt **OpenRace-Windows.zip** package. If you have the source code, follow the [build and offline verification instructions](#build-and-offline-verification) to generate the ZIP.

Extract the entire package to a local folder. It contains the following files.

```text
Install-OpenRace.ps1
RaceHub.Common.ps1
Set-RaceHubElevatedStartup.ps1
Diagnose-RaceHub.ps1
README.md
LICENSE
RaceHub/BepInEx/patchers/OpenRace.RaceHub.Preloader.dll
RaceHub/BepInEx/plugins/OpenRace.RaceHub.dll
SimHub/OpenRace.SimHub.dll
ATSR/Forte Formula Pro.atsrdevice
ATSR/Forte Formula Pro.atsreffects
ATSR/Forte Formula Pro.atsrcustom
```

You need **RaceHub 4.5.2**, **SimHub**, and **ATSR-Hub EVO**. The package includes presets for ATSR-Hub EVO 2.4.0. The installer downloads BepInEx 5.4.23.6 for Windows x64 from GitHub. [ATSR-Hub EVO](https://github.com/ATSR-Alex/ATSR-Hub-EVO/releases/tag/v2.4.0) · [BepInEx](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6)

Open 64-bit **Windows PowerShell** with standard privileges and go to the extracted folder. If you downloaded the package from a trusted source, unblock the scripts and run the installer.

```powershell
Get-ChildItem -File -Filter *.ps1 | Unblock-File
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Install-OpenRace.ps1
```

## Guided setup in SimHub

1. In **Add/remove features**, enable **OpenRace Asetek** and turn on **Show in left main menu**.
2. In **ATSR-Hub EVO → Device Hub**, import `ATSR/Forte Formula Pro.atsrdevice` as a **Universal Wheel Profile**.

   The preset configures each rotary as a simple encoder with **one RGB zone shared by its four physical LEDs**. If you select a position-based mode in RaceHub, each knob still has one RGB zone. To let RaceHub control a rotary's lighting, set its entry in `AuxLedIndices` to `-1`. The last three entries correspond to the left, right, and bottom rotaries.

3. **Optional effects preset.** Open **Effect Customization** on the wheel's **Device Hub** page. In the **Preset Manager**, use **Import Preset** to import `Forte Formula Pro.atsreffects`. Set it as the global default or assign it to the game or car you are using.
4. **Optional color theme.** On the wheel's **Custom Theme(s)** tab, use **Import Preset** to import `Forte Formula Pro.atsrcustom`. Assign it to a **Custom Theme** slot and select the same slot on the **Color Themes** page. [ATSR interface guide](https://storage.googleapis.com/vrs-media/assets/files/ATSR-Hub-EVO_R295-Setup.pdf#page=9)
5. Open **OpenRace Asetek**. In **Wheel ATSR layout**, select the name you gave the profile in the **Device Hub**. Click **Apply** and check that **Active ATSR layout** shows the same name. The wheel image previews the applied profile. To test a physical LED, assign **Pit Limiter** to one button in the ATSR editor. In iRacing, use a car with a pit limiter and check that the button LED changes when you turn the limiter on and off.

### Display, RPM, and flags (optional)

In SimHub's **Devices** section, add or enable **Asetek RaceHub LEDs and display** and choose a dashboard for the wheel. In the ATSR **Device Hub**, use a **Universal DDU** profile, export its LED profile, and import that file on the Asetek device's **LEDs** tab. In OpenRace, **RPM and flag ATSR layout (preview only)** controls the preview on that page. You can select the same DDU layout there and click **Apply**. The front-view image of the Forte Formula Pro comes from Asetek SimSports' RaceHub 4.5.2.

## RaceHub diagnostics

With RaceHub running, open PowerShell in the extracted folder and run the diagnostic script.

```powershell
.\Diagnose-RaceHub.ps1
```

If Windows does not show the process path, you can specify the installation folder or executable path.

```powershell
.\Diagnose-RaceHub.ps1 -RaceHubDirectory 'C:\path\to\RaceHub'
```

The script reports the process path, the SHA-256 hash of the RaceHub DLL, which BepInEx files are present, and the last lines of the logs. You can use the same information to troubleshoot manually.

- If both `BepInEx/LogOutput.log` and `BepInEx/config/BepInEx.cfg` are missing, check that the loader files are next to `UnityPlayer.dll`. If a `preloader_*.log` file exists in the Unity folder, check it for loader startup errors. [Official BepInEx troubleshooting guide](https://docs.bepinex.dev/articles/user_guide/troubleshooting.html)
- If the log shows `Skipping ... because of process filters` or an OpenRace `HarmonyException`, check that both RaceHub DLLs from the new ZIP are present. The 0.2.0 log shows `Loading [OpenRace Button LEDs 0.2.0]`.
- If the log shows `OpenRace could not verify the loaded RaceHub assembly metadata`, save the log and follow the recovery procedure.
- If the log shows `OpenRace LED hook is missing`, check for `BepInEx/patchers/OpenRace.RaceHub.Preloader.dll` and look for errors before `Chainloader started`.
- If the log shows `Found SHA-256` or the script reports `different build`, note the reported hash. The bridge enables LED control only for the verified RaceHub 4.5.2 build.

## First test

1. After the first launch, close SimHub. In `PluginsData/Common/OpenRace.SimHub.json`, set `"TestButton": 1` and keep `"TestColor": "#004080"`.
2. Restart SimHub with RaceHub running and the wheel connected. Start an iRacing session to generate game telemetry. The top-left button should turn blue while the dashboard, RPM LEDs, and flag LEDs continue to work. The RaceHub log should show `OpenRace applied its first LED frame to RaceHub's output`.
3. Close SimHub and confirm that the button returns to the color set by RaceHub. The bridge releases control on the next available frame, and the override frame expires after half a second.
4. Set `"TestButton": 0` again and restart SimHub. Configure a recognizable effect on the first button in ATSR and check that the LED responds to changes in telemetry.

The `BepInEx/LogOutput.log` file shows whether the bridge loaded and which buttons it found. To check the LED source, open **OpenRace Asetek** or search the SimHub log for `OpenRace` to see the result of layout discovery.

`ButtonLedIndices` lists one ATSR index for each of the ten buttons. The supplied layout uses ATSR indices 0–4 on the left and 5–9 on the right, ordered from top to bottom. `AuxLedIndices` maps the other seven zones. If you use your own layout with a different order, adjust the values. A value of `-1` leaves the zone under RaceHub control.

| `TestButton` | Zone | ATSR preset index |
|---|---|---|
| 11 | Left switch, inner side | 10 |
| 12 | Left switch, outer side | 11 |
| 13 | Right switch, inner side | 12 |
| 14 | Right switch, outer side | 13 |
| 15 | Left rotary | 14 |
| 16 | Right rotary | 15 |
| 17 | Bottom rotary | 16 |

Try values 11, 12, and 15 one at a time to test both sides of the left switch and the left rotary. Then reset `TestButton` to 0 and use the ATSR editor to configure colors and telemetry effects.

## Colors based on control state

For a rotary in **Incremental** mode, assign both rotation inputs in the ATSR editor to trigger an effect at each detent. You can also use effects tied to telemetry values to display the traction control level when the game exposes it.

The plugin reads switch states from RaceHub and absolute rotary positions from the wheel data RaceHub processes. You can add the following settings to the SimHub JSON file to override the color when a switch side is active or a knob is in the selected position.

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

- `SwitchActiveColors` follows the order of slots 11–14. In **Push Button** mode, the color follows the button press. In **Latched Button** mode, it follows the state RaceHub receives from the wheel.
- `RotaryPositionColors` contains one row each for the left, right, and bottom rotaries. Each row has 12 colors for positions 1 through 12. The color follows the physical position reported by the wheel in any mode. Check the position mapping in **Incremental** mode with your firmware and RaceHub versions.
- `null` lets ATSR control the color. If the control state is unavailable or expires, OpenRace falls back to the ATSR color for that zone.

In the SimHub properties panel, search for `SimHubPlugin.RotaryLeftPosition` and `SimHubPlugin.RotaryLeftMode` to compare what the plugin receives with the knob's physical position and its mode in RaceHub. Position 0 and mode -1 indicate unavailable data. Valid positions are 1–12. Modes 0, 1, and 2 correspond to Incremental, Position Based, and Position Pulse. The same properties exist for `RotaryRight` and `RotaryBottom`. Search for `SwitchLeft` or `SwitchRight` to check both sides of each switch.

To disable the prototype, close both applications and remove the three OpenRace DLLs from their respective folders.

## Build and offline verification

You need the .NET 8 SDK, the DLLs from the installed applications, and the BepInEx loader files listed above.

```powershell
dotnet build src/SimHub/OpenRace.SimHub.csproj -c Release "-p:SimHubDir=C:/Program Files (x86)/SimHub"
dotnet build src/RaceHub.Preloader/OpenRace.RaceHub.Preloader.csproj -c Release "-p:BepInExCoreDir=C:/RaceHub/Build/BepInEx/core"
dotnet build src/RaceHub/OpenRace.RaceHub.csproj -c Release "-p:RaceHubManagedDir=C:/RaceHub/Build/RaceHub™_Data/Managed" "-p:BepInExCoreDir=C:/RaceHub/Build/BepInEx/core"
dotnet run --project tests/OpenRace.Smoke -c Release
dotnet run --project tests/OpenRace.Preloader.Smoke -c Release "-p:BepInExCoreDir=C:/RaceHub/Build/BepInEx/core" -- "C:/RaceHub/Build/RaceHub™_Data/Managed/Assembly-CSharp.dll"
```

After all three Release builds finish, generate the package from the repository root.

```powershell
New-Item -ItemType Directory -Force artifacts | Out-Null
powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\scripts\New-OpenRacePackage.ps1 -OutputPath .\artifacts\OpenRace-Windows.zip
```

Distribute the generated ZIP. It contains the OpenRace DLLs, scripts, README, and presets. Install the prerequisites from their respective distributions.

The tests cover local UDP communication in both directions, packets from the previous version, ATSR layer compositing, state-based color selection, and override expiration. They also verify that layout settings can be saved with legacy settings, custom mappings, and test mode. The preloader test checks where the RaceHub DLL sends LED data and receives wheel state, then runs the callbacks in a test assembly. The layout is based on the Forte Formula Pro prefab included in RaceHub 4.5.2.
