using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Threading;
using OpenRace;

byte[] packet = new byte[ButtonFrame.Size];
ButtonFrame.Begin(packet);
int[] mapping = Enumerable.Repeat(-1, ButtonFrame.LedCount).ToArray();
mapping[0] = 2;
mapping[1] = 0;
mapping[8] = 1;
mapping[9] = 3;
mapping[16] = 2;
IList?[] layers =
{
    new[] { "#ff640000", "#00000000", "#204060" },
    new[] { "#80006400", "invalid", "#00202020" },
    null,
    new[] { "#000000ff", "#00000000", "#ff808080" }
};
AtsrColors.SetLedColors(packet, layers, mapping, brightness: 0.5);
Require(ButtonFrame.IsValid(packet), "Pack a versioned frame.");
Require(ReadColor(packet, 0) == (64, 64, 64), "Remap ATSR indices and apply the last opaque layer.");
Require(ReadColor(packet, 1) == (25, 25, 0), "Alpha blend ATSR layers, then scale brightness.");
Require(ReadColor(packet, 8) == (0, 0, 0), "Keep explicit black distinct from an absent color.");
Require(!ButtonFrame.HasColor(packet, 2) && !ButtonFrame.HasColor(packet, 9), "Skip unmapped and missing colors.");
Require(ReadColor(packet, 16) == (64, 64, 64), "Address the last rotary through the third mask byte.");

using var receiver = new ButtonFrameReceiver(0);
using var sender = new UdpClient(AddressFamily.InterNetwork);
Require(receiver.LocalEndpoint.Address.Equals(IPAddress.Loopback), "Listen only on localhost.");
Require(receiver.GetActivePacket() == null, "Use RaceHub colors at startup.");
sender.Send(Array.Empty<byte>(), 0, receiver.LocalEndpoint);
sender.Send(packet, packet.Length, receiver.LocalEndpoint);
WaitUntil(() =>
{
    receiver.ReadPending();
    return receiver.GetActivePacket()?.SequenceEqual(packet) == true;
}, "Read the ATSR frame from a real UDP socket.");

byte[] invalid = (byte[])packet.Clone();
invalid[6] |= 0x80;
Require(!ButtonFrame.IsValid(invalid), "Reject bits outside the 17 LED slots.");
sender.Send(invalid, invalid.Length, receiver.LocalEndpoint);
receiver.ReadPending();
Require(receiver.GetActivePacket()?.SequenceEqual(packet) == true, "Ignore a malformed frame.");
WaitUntil(() => receiver.GetActivePacket() == null, "Release colors when the sender stops.");

byte[] legacy = new byte[36];
new byte[] { (byte)'O', (byte)'R', (byte)'L', 1, 0, 2 }.CopyTo(legacy, 0);
legacy[33] = 42;
Require(ButtonFrame.IsValid(legacy) && ReadColor(legacy, 9) == (42, 0, 0) &&
    !ButtonFrame.HasColor(legacy, 10), "Keep receiving the previous SimHub plugin's ten-slot frames.");
sender.Send(legacy, legacy.Length, receiver.LocalEndpoint);
WaitUntil(() =>
{
    var replyTo = receiver.ReadPending();
    return replyTo == null && receiver.GetActivePacket()?.SequenceEqual(legacy) == true;
}, "Accept old frames without replying.");

sender.Send(packet, packet.Length, receiver.LocalEndpoint);
WaitUntil(() =>
{
    var replyTo = receiver.ReadPending();
    if (replyTo == null)
        return false;
    receiver.Reply(ControlFrame.Create(), replyTo);
    return receiver.GetActivePacket()?.SequenceEqual(packet) == true;
}, "Send control state to the current SimHub endpoint.");
sender.Client.ReceiveTimeout = 1000;
var responseEndpoint = new IPEndPoint(IPAddress.Any, 0);
Require(ControlFrame.IsValid(sender.Receive(ref responseEndpoint)) && responseEndpoint.Equals(receiver.LocalEndpoint),
    "Receive controls on the same socket.");
ButtonFrame.Begin(packet);
sender.Send(packet, packet.Length, receiver.LocalEndpoint);
WaitUntil(() =>
{
    receiver.ReadPending();
    return receiver.GetActivePacket() == null;
}, "Release the override on an empty frame.", 300);

DirectoryInfo folder = Directory.CreateTempSubdirectory("openrace-settings-");
try
{
    string path = Path.Combine(folder.FullName, "OpenRace.SimHub.json");
    BridgeSettings settings = BridgeSettings.Load(path);
    Require(settings.TestButton == 0 && settings.ButtonLedIndices!.SequenceEqual(Enumerable.Range(0, 10)),
        "Install with test mode off and the preset's identity map.");
    Require(settings.LedIndices.SequenceEqual(Enumerable.Range(0, 17)), "Use the full preset for a fresh install.");
    File.WriteAllText(path, File.ReadAllText(path).Replace("\"TestButton\": 0", "\"TestButton\": 17"));
    settings = BridgeSettings.Load(path);
    Require(settings.TestButton == 17 && settings.ParsedTestColor == 0xff004080, "Test a rotary zone individually.");

    File.WriteAllText(path, """{"ButtonLedIndices":[0,1,2,3,4,5,6,7,8,9],"TestButton":1,"TestColor":"#004080"}""");
    settings = BridgeSettings.Load(path);
    Require(settings.TestButton == 1 && settings.LedIndices.Skip(10).All(index => index == -1),
        "Keep legacy config and avoid interpreting its existing ATSR LEDs as auxiliaries.");

    File.WriteAllText(path, """
        {"AtsrDevice":null,"ButtonLedIndices":[0,1,2,3,4,5,6,7,8,9],"AuxLedIndices":[10,11,12,13,14,15,-1],
         "SwitchActiveColors":["#800000","#008000",null,null],
         "RotaryPositionColors":[["#604000",null,null,null,null,null,null,null,null,null,null,"#000080"],
                                 null,["#ffffff",null,null,null,null,null,null,null,null,null,null,null]]}
        """);
    BridgeSettings.SaveLayouts(path, "Forte Formula Pro", null);
    settings = BridgeSettings.Load(path);
    Require(settings.AtsrDevice == "Forte Formula Pro", "Replace a null layout selection.");
    byte[] controls = ControlFrame.Create();
    for (byte mode = 0; mode < 3; mode++)
    {
        ButtonFrame.Begin(packet);
        controls[ControlFrame.HeaderSize] = mode == 0 ? ControlFrame.Minus : (byte)(ControlFrame.Plus | ControlFrame.Latched);
        controls[ControlFrame.RotaryOffset(0)] = mode;
        controls[ControlFrame.RotaryOffset(0) + 1] = mode == 0 ? (byte)0 : (byte)11;
        controls[ControlFrame.RotaryOffset(2)] = mode;
        controls[ControlFrame.RotaryOffset(2) + 1] = 0;
        Require(ControlFrame.IsValid(controls), "Accept supported switch and rotary modes.");
        settings.ApplyControlColors(packet, controls, 0.5);
        Require(mode == 0
            ? ReadColor(packet, 10) == (64, 0, 0) && !ButtonFrame.HasColor(packet, 11)
            : ReadColor(packet, 11) == (0, 64, 0) && !ButtonFrame.HasColor(packet, 10),
            "Follow the active side for both momentary and latched switches.");
        Require(ReadColor(packet, 14) == (mode == 0 ? (48, 32, 0) : (0, 0, 64)),
            "Use the reported position at both ends of a rotary's range.");
        Require(!ButtonFrame.HasColor(packet, 16), "A disabled rotary remains under RaceHub control.");
    }

    ButtonFrame.Begin(packet);
    ButtonFrame.SetColor(packet, 14, 1, 2, 3);
    settings.ApplyControlColors(packet, ControlFrame.Create(), 1);
    Require(ReadColor(packet, 14) == (1, 2, 3) && !ButtonFrame.HasColor(packet, 10),
        "Keep ATSR colors for unknown controls.");
    controls[ControlFrame.RotaryOffset(0) + 1] = 12;
    Require(!ControlFrame.IsValid(controls), "Reject an out-of-range rotary position.");

    File.WriteAllText(path, """
        {"ButtonLedIndices":[9,8,7,6,5,4,3,2,1,-1],"TestButton":17,"TestColor":"#abcdef",
         "SwitchActiveColors":[null,"#008000",null,null],"User data":[{"custom-key":1.234567890123456789e-9},null,"   "]}
        """);
    const string device = "Forte \"Pro\" – layout 🏁";
    BridgeSettings.SaveLayouts(path, device, null);
    settings = BridgeSettings.Load(path);
    Require(settings.AtsrDevice == device && settings.TestButton == 17 && settings.ParsedTestColor == 0xffabcdef,
        "Save a named layout in a legacy file and keep its active test.");
    Require(settings.ButtonLedIndices!.SequenceEqual(new[] { 9, 8, 7, 6, 5, 4, 3, 2, 1, -1 }) &&
        settings.AuxLedIndices == null && settings.ActiveSwitchColors?[1] == 0xff008000,
        "Preserve custom mappings, colors and absent legacy fields.");
    BridgeSettings.SaveLayouts(path, null, "RPM e bandiere");
    settings = BridgeSettings.Load(path);
    Require(settings.AtsrDevice == device && settings.RpmPreviewDevice == "RPM e bandiere",
        "Save the preview source without changing the wheel source.");
    BridgeSettings.SaveLayouts(path, "", null);
    using var saved = JsonDocument.Parse(File.ReadAllText(path));
    JsonElement extension = saved.RootElement.GetProperty("User data");
    Require(saved.RootElement.GetProperty("AtsrDevice").GetString() == "" &&
        saved.RootElement.GetProperty("RpmPreviewDevice").GetString() == "RPM e bandiere" &&
        extension[0].GetProperty("custom-key").GetRawText() == "1.234567890123456789e-9" &&
        extension[1].ValueKind == JsonValueKind.Null && extension[2].GetString() == "   ",
        "Switch back to Automatico and preserve unknown JSON values.");
    BridgeSettings.SaveLayouts(path, device, "");
    settings = BridgeSettings.Load(path);
    Require(settings.AtsrDevice == device && settings.RpmPreviewDevice == "",
        "Save both selections together and disable RPM preview independently.");
    BridgeSettings.SavePageLanguage(path, "en");
    settings = BridgeSettings.Load(path);
    Require(settings.PageLanguage == "en" && settings.AtsrDevice == device &&
        settings.RpmPreviewDevice == "" && settings.TestButton == 17 && settings.LedIndices[0] == 9,
        "Save the page language independently of sources, mappings and test mode.");
    BridgeSettings.SaveLayouts(path, null, "Another ATSR layout");
    Require(BridgeSettings.Load(path).PageLanguage == "en", "Keep the selected language when applying layouts.");
    BridgeSettings.SavePageLanguage(path, "it");
    Require(BridgeSettings.Load(path).PageLanguage == "it", "Persist switching back to Italian.");
}
finally
{
    folder.Delete(recursive: true);
}

var previewColors = new uint?[AtsrColors.RevAndFlagLedCount];
var rpmColors = new string?[AtsrColors.RevLedCount];
rpmColors[0] = "#802000";
rpmColors[rpmColors.Length - 1] = "#002080";
IList?[] previewLayers = { rpmColors };
Require(AtsrColors.ComposeRevAndFlagColors(previewLayers, 0.5, previewColors) == AtsrColors.RevLedCount &&
    previewColors[2] == null && previewColors[3] == 0xff401000 && previewColors[17] == 0xff001040 && previewColors[18] == null,
    "Show a 15-LED source across the rev strip and leave the flags clear.");
var allLeds = new string?[AtsrColors.RevAndFlagLedCount];
allLeds[0] = "#ff0000";
allLeds[20] = "#0000ff";
previewLayers[0] = allLeds;
Require(AtsrColors.ComposeRevAndFlagColors(previewLayers, 1, previewColors) == AtsrColors.RevAndFlagLedCount &&
    previewColors[0] == 0xffff0000 && previewColors[3] == null && previewColors[20] == 0xff0000ff,
    "Place the flag banks at each end and clear disconnected rev LEDs.");
previewLayers[0] = new[] { "#ffffff" };
Require(AtsrColors.ComposeRevAndFlagColors(previewLayers, 1, previewColors) == 1 && previewColors.All(color => color == null),
    "Clear the preview when the selected layout doesn't map to the rev strip or flags.");

Console.WriteLine("Passed ATSR compositing, mapping, UDP, fallback and configuration.");

static (byte, byte, byte) ReadColor(byte[] packet, int slot)
{
    Require(ButtonFrame.HasColor(packet, slot), $"Expected an override for slot {slot}.");
    int start = ButtonFrame.ColorOffset(packet, slot);
    return (packet[start], packet[start + 1], packet[start + 2]);
}

static void WaitUntil(Func<bool> condition, string message, int timeoutMilliseconds = 2000)
{
    var timer = Stopwatch.StartNew();
    while (timer.ElapsedMilliseconds < timeoutMilliseconds)
    {
        if (condition())
            return;
        Thread.Sleep(5);
    }

    throw new InvalidOperationException(message);
}

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
