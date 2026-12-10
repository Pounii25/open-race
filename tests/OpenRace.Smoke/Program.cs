using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using OpenRace;

byte[] packet = new byte[ButtonFrame.Size];
ButtonFrame.Begin(packet);
int[] mapping = Enumerable.Repeat(-1, ButtonFrame.ButtonCount).ToArray();
mapping[0] = 2;
mapping[1] = 0;
mapping[8] = 1;
mapping[9] = 3;
IList?[] layers =
{
    new[] { "#ff640000", "#00000000", "#204060" },
    new[] { "#80006400", "invalid", "#00202020" },
    null,
    new[] { "#000000ff", "#00000000", "#ff808080" }
};
AtsrColors.SetButtonColors(packet, layers, mapping, brightness: 0.5);
Require(ButtonFrame.IsValid(packet), "Pack a versioned frame.");
Require(ReadColor(packet, 0) == (64, 64, 64), "Remap ATSR indices and apply the last opaque layer.");
Require(ReadColor(packet, 1) == (25, 25, 0), "Alpha blend ATSR layers, then scale brightness.");
Require(ReadColor(packet, 8) == (0, 0, 0), "Keep explicit black distinct from an absent color.");
Require(!ButtonFrame.HasColor(packet, 2) && !ButtonFrame.HasColor(packet, 9), "Skip unmapped and missing colors.");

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
invalid[5] |= 0x80;
Require(!ButtonFrame.IsValid(invalid), "Reject bits outside the ten button slots.");
sender.Send(invalid, invalid.Length, receiver.LocalEndpoint);
receiver.ReadPending();
Require(receiver.GetActivePacket()?.SequenceEqual(packet) == true, "Ignore a malformed frame.");
WaitUntil(() => receiver.GetActivePacket() == null, "Release colors when the sender stops.");

sender.Send(packet, packet.Length, receiver.LocalEndpoint);
WaitUntil(() =>
{
    receiver.ReadPending();
    return receiver.GetActivePacket() != null;
}, "Resume after new data arrives.");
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
    File.WriteAllText(path, File.ReadAllText(path).Replace("\"TestButton\": 0", "\"TestButton\": 1"));
    settings = BridgeSettings.Load(path);
    Require(settings.TestButton == 1 && settings.ParsedTestColor == 0xff004080, "Load a one-button test.");
}
finally
{
    folder.Delete(recursive: true);
}

Console.WriteLine("Passed ATSR compositing, mapping, UDP, fallback and configuration.");

static (byte, byte, byte) ReadColor(byte[] packet, int slot)
{
    Require(ButtonFrame.HasColor(packet, slot), $"Expected an override for slot {slot}.");
    int start = ButtonFrame.HeaderSize + 3 * slot;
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
