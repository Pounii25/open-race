using System;
using System.Collections;
using System.Globalization;
using System.Linq;

namespace OpenRace;

internal static class AtsrColors
{
    public const string DevicePrefix = "ATSRHubMain.Device_";
    public const string BrightnessProperty = "ATSRHubMain.NM_Brightness";
    public const int FlagLedCountPerSide = 3;
    public const int RevLedCount = 15;
    public const int RevAndFlagLedCount = RevLedCount + 2 * FlagLedCountPerSide;
    public static readonly string[] LayerSuffixes = { "_Background", "_Layer1", "_Layer2", "_Layer3" };

    public static string? FindLayout(string[] devices, string name)
    {
        string trimmed = name.Trim();
        return devices.FirstOrDefault(device => string.Equals(device, name, StringComparison.OrdinalIgnoreCase))
            ?? devices.FirstOrDefault(device => string.Equals(device, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    public static void SetLedColors(byte[] packet, IList?[] layers, int[] mapping, double brightness)
    {
        for (int slot = 0; slot < mapping.Length; slot++)
        {
            int index = mapping[slot];
            if (index >= 0 && ComposeLedColor(layers, index, brightness) is uint color)
                ButtonFrame.SetColor(packet, slot, (byte)(color >> 16), (byte)(color >> 8), (byte)color);
        }
    }

    // The preview orders the LEDs from left to right, with a bank of flags at each end.
    public static int ComposeRevAndFlagColors(IList?[] layers, double brightness, uint?[] colors)
    {
        int count = layers.Max(layer => layer?.Count ?? 0);
        Array.Clear(colors, 0, colors.Length);
        if (count != RevLedCount && count != RevAndFlagLedCount)
            return count;

        int offset = count == RevLedCount ? FlagLedCountPerSide : 0;
        for (int i = 0; i < count; i++)
            colors[i + offset] = ComposeLedColor(layers, i, brightness);
        return count;
    }

    private static uint? ComposeLedColor(IList?[] layers, int index, double brightness)
    {
        bool hasColor = false;
        double red = 0, green = 0, blue = 0;
        foreach (IList? layer in layers)
        {
            if (layer == null || index >= layer.Count || !TryParse(layer[index] as string, out uint argb))
                continue;

            hasColor = true;
            double opacity = (argb >> 24) / 255.0;
            red += (((argb >> 16) & 255) - red) * opacity;
            green += (((argb >> 8) & 255) - green) * opacity;
            blue += ((argb & 255) - blue) * opacity;
        }

        if (!hasColor)
            return null;

        return 0xff000000u | ((uint)Math.Round(red * brightness) << 16)
            | ((uint)Math.Round(green * brightness) << 8) | (uint)Math.Round(blue * brightness);
    }

    public static bool TryParse(string? value, out uint argb)
    {
        argb = 0;
        if (value == null)
            return false;

        string hex = value.StartsWith("#", StringComparison.Ordinal) ? value.Substring(1) : value;
        if ((hex.Length != 6 && hex.Length != 8) ||
            !uint.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out argb))
            return false;

        if (hex.Length == 6)
            argb |= 0xff000000;
        return true;
    }
}
