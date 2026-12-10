using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.Serialization;
using GameReaderCommon;
using SimHub.Plugins;

namespace OpenRace;

[PluginName("OpenRace Button LEDs")]
[PluginDescription("Sends ATSR-Hub EVO button colors to the OpenRace bridge in RaceHub.")]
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
    private bool hadColors;

    public PluginManager PluginManager { get; set; } = null!;

    public void Init(PluginManager pluginManager)
    {
        string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "PluginsData", "Common", "OpenRace.SimHub.json");
        try
        {
            settings = BridgeSettings.Load(path);
            sender = new UdpClient(AddressFamily.InterNetwork);
        }
        catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
            ex is SerializationException || ex is SocketException || ex is System.Xml.XmlException)
        {
            SimHub.Logging.Current.Error($"OpenRace could not start. Check {path}.", ex);
            return;
        }

        SimHub.Logging.Current.Info($"OpenRace started. Settings: {path}");
        if (settings.TestButton > 0)
            SimHub.Logging.Current.Info($"OpenRace test mode: button {settings.TestButton}, color {settings.TestColor}.");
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

            ButtonFrame.Begin(packet);
            if (settings.TestButton > 0)
            {
                uint color = settings.ParsedTestColor;
                ButtonFrame.SetColor(packet, settings.TestButton - 1, (byte)(color >> 16), (byte)(color >> 8), (byte)color);
            }
            else
            {
                ReadAtsrColors(pluginManager, settings, now);
            }

            bool hasColors = (packet[4] | packet[5]) != 0;
            if (hasColors || hadColors)
                Send(now);
            hadColors = hasColors;
        }
    }

    private void ReadAtsrColors(PluginManager manager, BridgeSettings config, long now)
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

        string? value = Convert.ToString(manager.GetPropertyValue(AtsrColors.BrightnessProperty), CultureInfo.InvariantCulture);
        double brightness = 1;
        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double percent) &&
            !double.IsNaN(percent) && !double.IsInfinity(percent))
            brightness = Math.Max(0, Math.Min(1, percent / 100));

        AtsrColors.SetButtonColors(packet, layers, config.ButtonLedIndices!, brightness);
    }

    private static string Normalize(string name) =>
        new string(name.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    private void Send(long now)
    {
        try
        {
            sender!.Send(packet, packet.Length, Destination);
        }
        catch (SocketException ex)
        {
            if (now >= nextSendWarning)
            {
                nextSendWarning = now + 5000;
                SimHub.Logging.Current.Warn("OpenRace could not send button colors to localhost.", ex);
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
        }
    }
}
