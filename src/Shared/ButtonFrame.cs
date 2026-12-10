namespace OpenRace;

internal static class ButtonFrame
{
    public const int Port = 37321;
    public const int ButtonCount = 10;
    public const int HeaderSize = 6;
    public const int Size = HeaderSize + ButtonCount * 3;
    private const int ValidBits = (1 << ButtonCount) - 1;

    public static void Begin(byte[] packet)
    {
        packet[0] = (byte)'O';
        packet[1] = (byte)'R';
        packet[2] = (byte)'L';
        packet[3] = 1;
        packet[4] = 0;
        packet[5] = 0;
    }

    public static void SetColor(byte[] packet, int slot, byte r, byte g, byte b)
    {
        packet[4 + slot / 8] |= (byte)(1 << (slot % 8));
        int offset = HeaderSize + slot * 3;
        packet[offset] = r;
        packet[offset + 1] = g;
        packet[offset + 2] = b;
    }

    public static bool IsValid(byte[] packet) =>
        packet.Length == Size &&
        packet[0] == 'O' && packet[1] == 'R' && packet[2] == 'L' && packet[3] == 1 &&
        (((packet[5] << 8) | packet[4]) & ~ValidBits) == 0;

    public static bool HasColor(byte[] packet, int slot) =>
        (packet[4 + slot / 8] & (1 << (slot % 8))) != 0;
}
