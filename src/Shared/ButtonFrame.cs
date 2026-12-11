namespace OpenRace;

internal static class ButtonFrame
{
    public const int Port = 37321;
    public const int ButtonCount = 10;
    public const int SwitchCount = 2;
    public const int SwitchLedCount = SwitchCount * 2;
    public const int RotaryCount = 3;
    public const int RotaryPositions = 12;
    public const int FirstRotary = ButtonCount + SwitchLedCount;
    public const int LedCount = FirstRotary + RotaryCount;
    public const int HeaderSize = 7;
    public const int Size = HeaderSize + LedCount * 3;
    private const int LegacyHeaderSize = 6;
    private const int LegacySize = LegacyHeaderSize + ButtonCount * 3;

    public static void Begin(byte[] packet)
    {
        packet[0] = (byte)'O';
        packet[1] = (byte)'R';
        packet[2] = (byte)'L';
        packet[3] = 2;
        packet[4] = 0;
        packet[5] = 0;
        packet[6] = 0;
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
        (packet.Length == Size || packet.Length == LegacySize) &&
        packet[0] == 'O' && packet[1] == 'R' && packet[2] == 'L' &&
        (packet.Length == Size ? packet[3] == 2 && packet[6] <= 1 : packet[3] == 1 && packet[5] <= 3);

    public static bool HasColors(byte[] packet) =>
        (packet[4] | packet[5] | (packet.Length == Size ? packet[6] : 0)) != 0;

    public static bool HasColor(byte[] packet, int slot) =>
        (packet.Length == Size || slot < ButtonCount) &&
        (packet[4 + slot / 8] & (1 << (slot % 8))) != 0;

    public static int ColorOffset(byte[] packet, int slot) =>
        (packet.Length == Size ? HeaderSize : LegacyHeaderSize) + slot * 3;
}
