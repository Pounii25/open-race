using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Reflection;
using BepInEx;
using Race_Hub_Scripts.Services.SteeringWheel;
using Race_Hub_Scripts.SimSportsDevices.DataObjects.HumanInterfaceObjects;
using Race_Hub_Scripts.SimSportsDevices.Devices.SteeringWheel;
using UnityEngine;

namespace OpenRace;

[BepInPlugin("openrace.buttonleds", "OpenRace Button LEDs", "0.1.3")]
public sealed class RaceHubPlugin : BaseUnityPlugin
{
    private readonly object mappingLock = new object();
    private SimSportsSteeringWheelForteFormulaDisplay? mappedWheel;
    private HIO_Device? mappedDevice;
    private IReadOnlyDictionary<HIO_LED, int>? buttonSlots;
    private ButtonFrameReceiver? receiver;
    private FieldInfo? callbackField;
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
            hook.SetValue(null, new Action<object>(ApplyButtonColors));
            callbackField = hook;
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
            receiver.ReadPending();
        }
        catch (SocketException ex)
        {
            Logger.LogError($"OpenRace receiver stopped: {ex}");
            StopBridge();
        }
    }

    private void ApplyButtonColors(object originalWheel)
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
                    buttonSlots = MapButtons(device);
                }

                byte[]? packet = receiver?.GetActivePacket();
                if (buttonSlots == null || packet == null)
                    return;

                foreach (var button in buttonSlots)
                {
                    if (!ButtonFrame.HasColor(packet, button.Value))
                        continue;

                    int offset = ButtonFrame.HeaderSize + button.Value * 3;
                    button.Key.SetColor(new Color32(packet[offset], packet[offset + 1], packet[offset + 2], 255));
                }

                if (!reportedFirstOverride)
                {
                    reportedFirstOverride = true;
                    Logger.LogInfo("OpenRace applied its first button LED frame to RaceHub's output.");
                }
            }
            catch (Exception ex)
            {
                overrideFailed = true;
                Logger.LogError($"OpenRace button LED overrides stopped: {ex}");
            }
        }
    }

    private IReadOnlyDictionary<HIO_LED, int>? MapButtons(HIO_Device device)
    {
        HIO_Button[] buttons = device.Buttons
            .Where(button => button.GetType() == typeof(HIO_Button) && button.Leds?.Count == 1 && button.Leds[0].TransmitLed)
            .OrderBy(button => button.InputMapping.Index)
            .ToArray();
        if (buttons.Length != ButtonFrame.ButtonCount ||
            buttons.Select(button => button.InputMapping.Index).Distinct().Count() != ButtonFrame.ButtonCount ||
            buttons.Select(button => button.Leds[0]).Distinct().Count() != ButtonFrame.ButtonCount)
        {
            Logger.LogWarning("OpenRace could not identify 10 distinct, physical button LEDs. No colors will be overridden.");
            return null;
        }

        var result = new Dictionary<HIO_LED, int>(ButtonFrame.ButtonCount);
        for (int i = 0; i < buttons.Length; i++)
            result.Add(buttons[i].Leds[0], i);

        Logger.LogInfo("OpenRace button slots (slot: RaceHub button index → LED index): " +
            string.Join(", ", buttons.Select((button, i) => $"{i + 1}: {button.InputMapping.Index} → {button.Leds[0].Index}")));
        return result;
    }

    private void OnDestroy() => StopBridge();

    private void StopBridge()
    {
        callbackField?.SetValue(null, null);
        callbackField = null;
        receiver?.Dispose();
        receiver = null;
    }
}
