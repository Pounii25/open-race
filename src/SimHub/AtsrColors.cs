using System;
using System.Collections;
using System.Globalization;

namespace OpenRace;

internal static class AtsrColors
{
    public const string DevicePrefix = "ATSRHubMain.Device_";
    public const string BrightnessProperty = "ATSRHubMain.NM_Brightness";
    public static readonly string[] LayerSuffixes = { "_Background", "_Layer1", "_Layer2", "_Layer3" };

    public static void SetButtonColors(byte[] packet, IList?[] layers, int[] mapping, double brightness)
    {
        for (int slot = 0; slot < mapping.Length; slot++)
        {
            int index = mapping[slot];
            if (index < 0)
                continue;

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

            if (hasColor)
            {
                ButtonFrame.SetColor(packet, slot, (byte)Math.Round(red * brightness),
                    (byte)Math.Round(green * brightness), (byte)Math.Round(blue * brightness));
            }
        }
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
