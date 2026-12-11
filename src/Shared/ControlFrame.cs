namespace OpenRace;

internal static class ControlFrame
{
    public const byte Unknown = 255;
    public const byte Minus = 1;
    public const byte Plus = 2;
    public const byte Latched = 4;
    public const int HeaderSize = 4;
    public const int Size = HeaderSize + ButtonFrame.SwitchCount + ButtonFrame.RotaryCount * 2;

    public static byte[] Create()
    {
        var packet = new byte[Size];
        packet[0] = (byte)'O';
        packet[1] = (byte)'R';
        packet[2] = (byte)'I';
        packet[3] = 1;
        for (int i = HeaderSize; i < packet.Length; i++)
            packet[i] = Unknown;
        return packet;
    }

    public static int RotaryOffset(int index) => HeaderSize + ButtonFrame.SwitchCount + index * 2;

    public static bool IsValid(byte[] packet)
    {
        if (packet.Length != Size || packet[0] != 'O' || packet[1] != 'R' || packet[2] != 'I' || packet[3] != 1)
            return false;

        for (int i = 0; i < ButtonFrame.SwitchCount; i++)
        {
            byte state = packet[HeaderSize + i];
            if (state > 7 && state != Unknown)
                return false;
        }

        for (int i = 0; i < ButtonFrame.RotaryCount; i++)
        {
            int offset = RotaryOffset(i);
            if ((packet[offset] > 2 && packet[offset] != Unknown) ||
                (packet[offset + 1] >= ButtonFrame.RotaryPositions && packet[offset + 1] != Unknown))
                return false;
        }

        return true;
    }
}
