using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Threading;

namespace OpenRace;

internal sealed class ButtonFrameReceiver : IDisposable
{
    private static readonly long FrameTimeout = Stopwatch.Frequency / 2;
    private readonly UdpClient socket;
    private ReceivedFrame? latest;

    public ButtonFrameReceiver(int port)
    {
        socket = new UdpClient(AddressFamily.InterNetwork);
        try
        {
            socket.ExclusiveAddressUse = true;
            socket.Client.Bind(new IPEndPoint(IPAddress.Loopback, port));
            socket.Client.Blocking = false;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    internal IPEndPoint LocalEndpoint => (IPEndPoint)socket.Client.LocalEndPoint!;

    public IPEndPoint? ReadPending()
    {
        byte[]? newest = null;
        IPEndPoint? replyTo = null;
        IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
        try
        {
            for (int i = 0; i < 32 && socket.Client.Poll(0, SelectMode.SelectRead); i++)
            {
                byte[] packet = socket.Receive(ref remote);
                if (IPAddress.IsLoopback(remote.Address) && ButtonFrame.IsValid(packet))
                {
                    newest = packet;
                    replyTo = packet.Length == ButtonFrame.Size ? remote : null;
                }
            }
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.WouldBlock ||
            ex.SocketErrorCode == SocketError.ConnectionReset)
        {
            // A departed SimHub client can generate an ICMP error when we reply.
        }

        if (newest != null)
            Volatile.Write(ref latest, new ReceivedFrame(newest, Stopwatch.GetTimestamp()));

        return replyTo;
    }

    public void Reply(byte[] packet, IPEndPoint destination)
    {
        try
        {
            socket.Send(packet, packet.Length, destination);
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.WouldBlock ||
            ex.SocketErrorCode == SocketError.ConnectionReset)
        {
            // SimHub will request another snapshot with its next frame.
        }
    }

    public byte[]? GetActivePacket()
    {
        ReceivedFrame? frame = Volatile.Read(ref latest);
        if (frame == null || Stopwatch.GetTimestamp() - frame.Timestamp > FrameTimeout ||
            !ButtonFrame.HasColors(frame.Packet))
            return null;

        return frame.Packet;
    }

    public void Dispose()
    {
        Volatile.Write(ref latest, null);
        socket.Dispose();
    }

    private sealed class ReceivedFrame
    {
        public ReceivedFrame(byte[] packet, long timestamp)
        {
            Packet = packet;
            Timestamp = timestamp;
        }

        public byte[] Packet { get; }
        public long Timestamp { get; }
    }
}
