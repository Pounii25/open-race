using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Serialization;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Media;
using GameReaderCommon;
using SimHub.Plugins;

namespace OpenRace;

[PluginName(DisplayName)]
[PluginDescription("Sends ATSR-Hub EVO button, switch and rotary colors to RaceHub.")]
[PluginAuthor("OpenRace")]
public sealed class SimHubPlugin : IDataPlugin, IWPFSettingsV2
{
    private const string DisplayName = "OpenRace Asetek";
    private static readonly IPEndPoint Destination = new IPEndPoint(IPAddress.Loopback, ButtonFrame.Port);
    private static readonly string SettingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
        "PluginsData", "Common", "OpenRace.SimHub.json");
    private static readonly object SettingsFileSync = new object();
    private readonly object sync = new object();
    private readonly Stopwatch clock = Stopwatch.StartNew();
    private readonly byte[] packet = new byte[ButtonFrame.Size];
    private readonly IList?[] layers = new IList?[AtsrColors.LayerSuffixes.Length];
    private UdpClient? sender;
    private BridgeSettings? settings;
    private long nextFrame;
    private long nextDiscovery;
    private long nextSendWarning;
    private string? source;
    private string? activeDevice;
    private string[] devices = Array.Empty<string>();
    private string? discoveryStatus;
    private ControlSnapshot? controls;

    public PluginManager PluginManager { get; set; } = null!;

    public string LeftMenuTitle => DisplayName;
    public ImageSource PictureIcon => AtsrSettingsControl.MenuIcon;

    public Control GetWPFSettingsControl(PluginManager pluginManager) => new AtsrSettingsControl(this, pluginManager);

    public void Init(PluginManager pluginManager)
    {
        try
        {
            lock (SettingsFileSync)
                settings = BridgeSettings.Load(SettingsPath);
            sender = new UdpClient(AddressFamily.InterNetwork);
            sender.Connect(Destination);
            sender.Client.Blocking = false;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
            ex is InvalidDataException || ex is SerializationException || ex is SocketException || ex is System.Xml.XmlException)
        {
            SimHub.Logging.Current.Error($"OpenRace could not start. Check {SettingsPath}.", ex);
            sender?.Dispose();
            sender = null;
            return;
        }

        SimHub.Logging.Current.Info($"OpenRace started. Settings: {SettingsPath}");
        RegisterControlProperties(pluginManager);
        if (settings.TestButton > 0)
            SimHub.Logging.Current.Info($"OpenRace test mode: LED slot {settings.TestButton}, color {settings.TestColor}.");
    }

    internal (string ConfiguredDevice, string PreviewDevice, string[] Devices, string? ActiveDevice, bool TestMode, bool Running) GetLayoutState()
    {
        lock (sync)
            return (settings?.AtsrDevice ?? "", settings?.RpmPreviewDevice ?? "", devices,
                activeDevice, settings?.TestButton > 0, sender != null);
    }

    internal bool IsPageInEnglish()
    {
        lock (sync)
            return settings?.PageLanguage == "en";
    }

    internal void SavePageLanguage(bool english)
    {
        string language = english ? "en" : "it";
        lock (SettingsFileSync)
        {
            BridgeSettings.SavePageLanguage(SettingsPath, language);
            lock (sync)
                if (settings != null)
                    settings.PageLanguage = language;
        }
    }

    internal void ApplyLayouts(string? device, string? rpmPreviewDevice)
    {
        lock (SettingsFileSync)
        {
            lock (sync)
            {
                if (settings == null || sender == null)
                    throw new InvalidOperationException("OpenRace is not running.");
            }

            // Let the telemetry loop continue while writing to disk.
            BridgeSettings.SaveLayouts(SettingsPath, device, rpmPreviewDevice);
            lock (sync)
            {
                if (rpmPreviewDevice != null)
                    settings.RpmPreviewDevice = rpmPreviewDevice;

                if (device == null)
                    return;

                settings.AtsrDevice = device;
                source = null;
                activeDevice = null;
                nextDiscovery = 0;
                nextFrame = 0;
            }
        }
    }

    internal void CopyWheelPreview(byte[] destination)
    {
        lock (sync)
        {
            if (sender != null && nextFrame != 0 && clock.ElapsedMilliseconds < nextFrame + 500)
                Buffer.BlockCopy(packet, 0, destination, 0, packet.Length);
            else
                ButtonFrame.Begin(destination);
        }
    }

    public void DataUpdate(PluginManager pluginManager, ref GameData data)
    {
        lock (sync)
        {
            if (sender == null || settings == null)
                return;

            long now = clock.ElapsedMilliseconds;
            if (now < nextFrame)
                return;
            nextFrame = now + 33;

            if (now >= nextDiscovery)
                DiscoverAtsrLayout(pluginManager, settings.AtsrDevice, now);

            ReadControls(sender, now);
            ButtonFrame.Begin(packet);
            if (settings.TestButton > 0)
            {
                uint color = settings.ParsedTestColor;
                ButtonFrame.SetColor(packet, settings.TestButton - 1, (byte)(color >> 16), (byte)(color >> 8), (byte)color);
            }
            else
            {
                double brightness = ReadBrightness(pluginManager);
                ReadAtsrColors(pluginManager, settings, brightness);
                byte[]? state = CurrentControls(now);
                if (state != null)
                    settings.ApplyControlColors(packet, state, brightness);
            }

            Send(now);
        }
    }

    private void DiscoverAtsrLayout(PluginManager manager, string? configuredDevice, long now)
    {
        nextDiscovery = now + 2000;
        string background = AtsrColors.LayerSuffixes[0];
        devices = manager.GetAllPropertiesNames()
            .Where(name => name.Length > AtsrColors.DevicePrefix.Length + background.Length &&
                name.StartsWith(AtsrColors.DevicePrefix, StringComparison.OrdinalIgnoreCase) &&
                name.EndsWith(background, StringComparison.OrdinalIgnoreCase))
            .Select(name => name.Substring(AtsrColors.DevicePrefix.Length,
                name.Length - AtsrColors.DevicePrefix.Length - background.Length))
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        if (string.IsNullOrWhiteSpace(configuredDevice))
        {
            string[] matches = devices.Where(name => Normalize(name).Contains("FORTEFORMULAPRO")).ToArray();
            source = matches.Length == 1 ? matches[0] : null;
        }
        else
        {
            source = AtsrColors.FindLayout(devices, configuredDevice!);
        }

        string status = source == null
            ? $"OpenRace is waiting for one matching ATSR layout. Available: {string.Join(", ", devices)}"
            : $"OpenRace selected ATSR layout: {source}";
        if (status != discoveryStatus)
        {
            discoveryStatus = status;
            SimHub.Logging.Current.Info(status);
        }
    }

    private void ReadAtsrColors(PluginManager manager, BridgeSettings config, double brightness)
    {
        activeDevice = null;
        if (source == null)
            return;

        if (ReadAtsrLayers(manager, source, layers))
            activeDevice = source;

        AtsrColors.SetLedColors(packet, layers, config.LedIndices, brightness);
    }

    internal static bool ReadAtsrLayers(PluginManager manager, string device, IList?[] output)
    {
        string prefix = AtsrColors.DevicePrefix + device;
        bool hasData = false;
        for (int i = 0; i < output.Length; i++)
        {
            output[i] = manager.GetPropertyValue(prefix + AtsrColors.LayerSuffixes[i]) as IList;
            hasData |= output[i]?.Count > 0;
        }
        return hasData;
    }

    internal static double ReadBrightness(PluginManager manager)
    {
        string? value = Convert.ToString(manager.GetPropertyValue(AtsrColors.BrightnessProperty), CultureInfo.InvariantCulture);
        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double percent) &&
            !double.IsNaN(percent) && !double.IsInfinity(percent))
            return Math.Max(0, Math.Min(1, percent / 100));
        return 1;
    }

    private void ReadControls(UdpClient client, long now)
    {
        IPEndPoint source = Destination;
        try
        {
            for (int i = 0; i < 32 && client.Client.Poll(0, SelectMode.SelectRead); i++)
            {
                byte[] state = client.Receive(ref source);
                if (ControlFrame.IsValid(state))
                    Volatile.Write(ref controls, new ControlSnapshot(state, now));
            }
        }
        catch (SocketException ex)
        {
            if (ex.SocketErrorCode == SocketError.WouldBlock)
                return;
            // A missing receiver can produce an ICMP error on the connected socket.
            Volatile.Write(ref controls, null);
        }
    }

    private byte[]? CurrentControls(long now)
    {
        ControlSnapshot? snapshot = Volatile.Read(ref controls);
        return snapshot != null && now - snapshot.ReceivedAt <= 500 ? snapshot.Packet : null;
    }

    private int ControlValue(int offset)
    {
        byte value = CurrentControls(clock.ElapsedMilliseconds)?[offset] ?? ControlFrame.Unknown;
        return value == ControlFrame.Unknown ? -1 : value;
    }

    private int SwitchValue(int offset, byte flag)
    {
        int state = ControlValue(offset);
        return state < 0 ? -1 : (state & flag) != 0 ? 1 : 0;
    }

    private void RegisterControlProperties(PluginManager manager)
    {
        string[] names = { "Left", "Right", "Bottom" };
        for (int i = 0; i < ButtonFrame.RotaryCount; i++)
        {
            int offset = ControlFrame.RotaryOffset(i);
            manager.AttachDelegate($"Rotary{names[i]}Position", typeof(SimHubPlugin),
                () => ControlValue(offset + 1) + 1, "Rotary position (1–12, 0 when unknown).");
            manager.AttachDelegate($"Rotary{names[i]}Mode", typeof(SimHubPlugin),
                () => ControlValue(offset), "Rotary mode (0 incremental, 1 position based, 2 position pulse, -1 when unknown).");
        }

        for (int i = 0; i < ButtonFrame.SwitchCount; i++)
        {
            int offset = ControlFrame.HeaderSize + i;
            string prefix = $"Switch{names[i]}";
            manager.AttachDelegate(prefix + "Minus", typeof(SimHubPlugin),
                () => SwitchValue(offset, ControlFrame.Minus), "Inward switch input (1 active, 0 inactive, -1 when unknown).");
            manager.AttachDelegate(prefix + "Plus", typeof(SimHubPlugin),
                () => SwitchValue(offset, ControlFrame.Plus), "Outward switch input (1 active, 0 inactive, -1 when unknown).");
            manager.AttachDelegate(prefix + "Mode", typeof(SimHubPlugin),
                () => SwitchValue(offset, ControlFrame.Latched), "Switch mode (0 push, 1 latched, -1 when unknown).");
        }
    }

    private sealed class ControlSnapshot
    {
        public ControlSnapshot(byte[] packet, long receivedAt)
        {
            Packet = packet;
            ReceivedAt = receivedAt;
        }

        public byte[] Packet { get; }
        public long ReceivedAt { get; }
    }

    private static string Normalize(string name) =>
        new string(name.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    private void Send(long now)
    {
        try
        {
            sender!.Send(packet, packet.Length);
        }
        catch (SocketException ex)
        {
            if (now >= nextSendWarning)
            {
                nextSendWarning = now + 5000;
                SimHub.Logging.Current.Warn("OpenRace could not send LED colors to localhost.", ex);
            }
        }
    }

    public void End(PluginManager pluginManager)
    {
        lock (sync)
        {
            if (sender == null)
                return;

            ButtonFrame.Begin(packet);
            Send(clock.ElapsedMilliseconds);
            sender.Dispose();
            sender = null;
            activeDevice = null;
            Volatile.Write(ref controls, null);
        }
    }
}
