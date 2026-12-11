using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using BepInEx;
using Race_Hub_Scripts.Services.SteeringWheel;
using Race_Hub_Scripts.SimSportsDevices.DataObjects.HumanInterfaceObjects;
using Race_Hub_Scripts.SimSportsDevices.DataObjects.HumanInterfaceObjects.DataTypes;
using Race_Hub_Scripts.SimSportsDevices.Devices.SteeringWheel;
using UnityEngine;

namespace OpenRace;

[BepInPlugin("openrace.buttonleds", "OpenRace Button LEDs", "0.2.0")]
public sealed class RaceHubPlugin : BaseUnityPlugin
{
    private readonly object mappingLock = new object();
    private SimSportsSteeringWheelForteFormulaDisplay? mappedWheel;
    private HIO_Device? mappedDevice;
    private IReadOnlyDictionary<HIO_LED, int>? ledSlots;
    private HIO_RockerSwitch[] switches = Array.Empty<HIO_RockerSwitch>();
    private HIO_AbsoluteEncoder[] rotaries = Array.Empty<HIO_AbsoluteEncoder>();
    private ButtonFrameReceiver? receiver;
    private FieldInfo? callbackField;
    private FieldInfo? statusCallbackField;
    private SimSportsSteeringWheelForteFormulaDisplay? statusWheel;
    private HIO_Device? statusDevice;
    private long lastWheelStatus;
    private bool reportedFirstOverride;
    private bool overrideFailed;

    private void Awake()
    {
        try
        {
            FieldInfo? hook = typeof(SteeringWheelCommunicationService).GetField(
                RaceHubHook.CallbackField, BindingFlags.Static | BindingFlags.NonPublic);
            if (hook?.FieldType != typeof(Action<object>))
            {
                Logger.LogError("OpenRace LED hook is missing. Check the OpenRace preloader log and " +
                    "BepInEx/patchers/OpenRace.RaceHub.Preloader.dll.");
                return;
            }

            receiver = new ButtonFrameReceiver(ButtonFrame.Port);
            hook.SetValue(null, new Action<object>(ApplyLedColors));
            callbackField = hook;
            FieldInfo? statusHook = typeof(SteeringWheelWithDisplayCommunicationService).GetField(
                RaceHubHook.StatusCallbackField, BindingFlags.Static | BindingFlags.NonPublic);
            if (statusHook?.FieldType == typeof(Action<object>))
            {
                statusHook.SetValue(null, new Action<object>(WheelStatusReceived));
                statusCallbackField = statusHook;
            }
            else
                Logger.LogWarning("OpenRace rotary positions require the updated RaceHub preloader.");

            Logger.LogInfo($"OpenRace is listening on {receiver.LocalEndpoint}.");
        }
        catch (Exception ex)
        {
            Logger.LogError($"OpenRace initialization failed: {ex}");
            StopBridge();
        }
    }

    private void Update()
    {
        if (receiver == null)
            return;

        try
        {
            IPEndPoint? replyTo = receiver.ReadPending();
            if (replyTo != null)
                receiver.Reply(ReadControls(), replyTo);
        }
        catch (SocketException ex)
        {
            Logger.LogError($"OpenRace receiver stopped: {ex}");
            StopBridge();
        }
    }

    private void ApplyLedColors(object originalWheel)
    {
        if (!(originalWheel is SimSportsSteeringWheelForteFormulaDisplay wheel))
            return;

        HIO_Device? device = wheel.HIODevice;
        if (device == null)
            return;

        lock (mappingLock)
        {
            if (overrideFailed)
                return;

            try
            {
                if (!ReferenceEquals(mappedWheel, wheel) || !ReferenceEquals(mappedDevice, device))
                {
                    mappedWheel = wheel;
                    mappedDevice = device;
                    ledSlots = MapLeds(device);
                }

                byte[]? packet = receiver?.GetActivePacket();
                if (ledSlots == null || packet == null)
                    return;

                bool applied = false;
                foreach (var led in ledSlots)
                {
                    if (!ButtonFrame.HasColor(packet, led.Value))
                        continue;

                    int offset = ButtonFrame.ColorOffset(packet, led.Value);
                    led.Key.SetColor(new Color32(packet[offset], packet[offset + 1], packet[offset + 2], 255));
                    applied = true;
                }

                if (applied && !reportedFirstOverride)
                {
                    reportedFirstOverride = true;
                    Logger.LogInfo("OpenRace applied its first LED frame to RaceHub's output.");
                }
            }
            catch (Exception ex)
            {
                overrideFailed = true;
                Logger.LogError($"OpenRace LED overrides stopped: {ex}");
            }
        }
    }

    private IReadOnlyDictionary<HIO_LED, int> MapLeds(HIO_Device device)
    {
        var result = new Dictionary<HIO_LED, int>();
        HIO_Button[] buttons = device.Buttons
            .Where(button => button.GetType() == typeof(HIO_Button) && button.Leds?.Count == 1 && button.Leds[0].TransmitLed)
            .OrderBy(button => button.InputMapping.Index)
            .ToArray();
        if (buttons.Length == ButtonFrame.ButtonCount &&
            buttons.Select(button => button.InputMapping.Index).Distinct().Count() == ButtonFrame.ButtonCount)
        {
            AddLedGroup(device, result, "buttons", buttons.Select((button, i) => (button.Leds[0], i)));
        }
        else
            Logger.LogWarning("OpenRace could not identify the ten physical buttons.");

        switches = device.RockerSwitches.OrderBy(control => control.InputMapping.Index).ToArray();
        if (switches.Length == ButtonFrame.SwitchCount &&
            switches.Select(control => control.InputMapping.Index).SequenceEqual(Enumerable.Range(0, ButtonFrame.SwitchCount)) &&
            switches.All(control => control.Buttons.Count == 2 &&
                control.Buttons.Select(side => side.InputMapping.Index).OrderBy(index => index).SequenceEqual(new[] { 0, 1 }) &&
                control.Buttons.All(side => side.Leds.Count == 1)))
        {
            AddLedGroup(device, result, "switches", switches.SelectMany((control, i) => control.Buttons
                .Select(side => (side.Leds[0], ButtonFrame.ButtonCount + 2 * i + side.InputMapping.Index))));
        }
        else
        {
            switches = Array.Empty<HIO_RockerSwitch>();
            Logger.LogWarning("OpenRace could not identify the two switch LED pairs.");
        }

        rotaries = device.AbsoluteEncoders.OrderBy(control => control.InputMapping.Index).ToArray();
        if (rotaries.Length == ButtonFrame.RotaryCount &&
            rotaries.Select(control => control.InputMapping.Index).SequenceEqual(Enumerable.Range(0, ButtonFrame.RotaryCount)) &&
            rotaries.All(control => control.Steps == ButtonFrame.RotaryPositions && control.HIO_LEDs.Count == 4))
        {
            AddLedGroup(device, result, "rotaries", rotaries.SelectMany((control, i) => control.HIO_LEDs
                .Select(led => (led, ButtonFrame.FirstRotary + i))));
        }
        else
        {
            rotaries = Array.Empty<HIO_AbsoluteEncoder>();
            Logger.LogWarning("OpenRace could not identify the three rotary LED groups.");
        }
        return result;
    }

    private void AddLedGroup(HIO_Device device, Dictionary<HIO_LED, int> slots, string group,
        IEnumerable<(HIO_LED Led, int Slot)> entries)
    {
        var mapping = entries.ToArray();
        if (mapping.Any(entry => !entry.Led.TransmitLed || !device.LEDs.Contains(entry.Led) || slots.ContainsKey(entry.Led)) ||
            mapping.Select(entry => entry.Led.Index).Distinct().Count() != mapping.Length)
        {
            Logger.LogWarning($"OpenRace found invalid or overlapping LEDs for {group}.");
            return;
        }

        foreach (var entry in mapping)
            slots.Add(entry.Led, entry.Slot);

        Logger.LogInfo($"OpenRace {group} (slot → RaceHub LED index): " +
            string.Join(", ", mapping.GroupBy(entry => entry.Slot).Select(slot =>
                $"{slot.Key + 1} → {string.Join("/", slot.Select(entry => entry.Led.Index))}")));
    }

    private byte[] ReadControls()
    {
        byte[] packet = ControlFrame.Create();
        lock (mappingLock)
        {
            if (mappedWheel?.connected != true || !ReferenceEquals(mappedWheel.HIODevice, mappedDevice))
                return packet;

            for (int i = 0; i < switches.Length; i++)
            {
                HIO_RockerSwitch control = switches[i];
                packet[ControlFrame.HeaderSize + i] = (byte)((control.PressedMinus ? ControlFrame.Minus : 0) |
                    (control.PressedPlus ? ControlFrame.Plus : 0) |
                    (control.Mode == ButtonMode.Toggle ? ControlFrame.Latched : 0));
            }

            if (ReferenceEquals(mappedWheel, statusWheel) && ReferenceEquals(mappedDevice, statusDevice) &&
                Stopwatch.GetTimestamp() - lastWheelStatus <= 3 * Stopwatch.Frequency)
            {
                for (int i = 0; i < rotaries.Length; i++)
                {
                    HIO_AbsoluteEncoder control = rotaries[i];
                    int offset = ControlFrame.RotaryOffset(i);
                    int mode = (int)control.Mode;
                    int position = control.AbsolutePosition;
                    if (mode >= 0 && mode <= 2)
                    {
                        packet[offset] = (byte)mode;
                        if (position >= 0 && position < ButtonFrame.RotaryPositions)
                            packet[offset + 1] = (byte)position;
                    }
                }
            }
        }
        return packet;
    }

    private void WheelStatusReceived(object originalWheel)
    {
        if (!(originalWheel is SimSportsSteeringWheelForteFormulaDisplay wheel))
            return;

        lock (mappingLock)
        {
            statusWheel = wheel;
            statusDevice = wheel.HIODevice;
            lastWheelStatus = Stopwatch.GetTimestamp();
        }
    }

    private void OnDestroy() => StopBridge();

    private void StopBridge()
    {
        callbackField?.SetValue(null, null);
        callbackField = null;
        statusCallbackField?.SetValue(null, null);
        statusCallbackField = null;
        receiver?.Dispose();
        receiver = null;
    }
}
