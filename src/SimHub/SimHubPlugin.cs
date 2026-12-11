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
using GameReaderCommon;
using SimHub.Plugins;

namespace OpenRace;

[PluginName("OpenRace Button LEDs")]
[PluginDescription("Sends ATSR-Hub EVO button, switch and rotary colors to RaceHub.")]
[PluginAuthor("OpenRace")]
public sealed class SimHubPlugin : IDataPlugin
{
    private static readonly IPEndPoint Destination = new IPEndPoint(IPAddress.Loopback, ButtonFrame.Port);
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
    private string? discoveryStatus;
    private ControlSnapshot? controls;

    public PluginManager PluginManager { get; set; } = null!;

    public void Init(PluginManager pluginManager)
    {
        string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PluginsData", "Common", "OpenRace.SimHub.json");
        try
        {
            settings = BridgeSettings.Load(path);
            sender = new UdpClient(AddressFamily.InterNetwork);
            sender.Connect(Destination);
            sender.Client.Blocking = false;
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
            ex is InvalidDataException || ex is SerializationException || ex is SocketException || ex is System.Xml.XmlException)
        {
            SimHub.Logging.Current.Error($"OpenRace could not start. Check {path}.", ex);
            sender?.Dispose();
            sender = null;
            return;
        }

        SimHub.Logging.Current.Info($"OpenRace started. Settings: {path}");
        RegisterControlProperties(pluginManager);
        if (settings.TestButton > 0)
            SimHub.Logging.Current.Info($"OpenRace test mode: LED slot {settings.TestButton}, color {settings.TestColor}.");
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
                ReadAtsrColors(pluginManager, settings, now, brightness);
                byte[]? state = CurrentControls(now);
                if (state != null)
                    settings.ApplyControlColors(packet, state, brightness);
            }

            Send(now);
        }
    }

    private void ReadAtsrColors(PluginManager manager, BridgeSettings config, long now, double brightness)
    {
        if (now >= nextDiscovery)
        {
            nextDiscovery = now + 2000;
            string background = AtsrColors.LayerSuffixes[0];
            string[] devices = manager.GetAllPropertiesNames()
                .Where(name => name.StartsWith(AtsrColors.DevicePrefix, StringComparison.OrdinalIgnoreCase) &&
                    name.EndsWith(background, StringComparison.OrdinalIgnoreCase))
                .Select(name => name.Substring(AtsrColors.DevicePrefix.Length,
                    name.Length - AtsrColors.DevicePrefix.Length - background.Length))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            string[] matches = string.IsNullOrEmpty(config.AtsrDevice)
                ? devices.Where(name => Normalize(name).Contains("FORTEFORMULAPRO")).ToArray()
                : devices.Where(name => string.Equals(name, config.AtsrDevice, StringComparison.OrdinalIgnoreCase)).ToArray();
            string? selected = matches.Length == 1 ? matches[0] : null;
            string status = selected == null
                ? $"OpenRace is waiting for one matching ATSR layout. Available: {string.Join(", ", devices)}"
                : $"OpenRace is reading ATSR layout: {selected}";
            if (status != discoveryStatus)
            {
                discoveryStatus = status;
                SimHub.Logging.Current.Info(status);
            }
            source = selected;
        }

        if (source == null)
            return;

        string prefix = AtsrColors.DevicePrefix + source;
        for (int i = 0; i < layers.Length; i++)
            layers[i] = manager.GetPropertyValue(prefix + AtsrColors.LayerSuffixes[i]) as IList;

        AtsrColors.SetLedColors(packet, layers, config.LedIndices, brightness);
    }

    private static double ReadBrightness(PluginManager manager)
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
            Volatile.Write(ref controls, null);
        }
    }
}
