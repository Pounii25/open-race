using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Xml;

namespace OpenRace;

[DataContract]
internal sealed class BridgeSettings
{
    [DataMember]
    public string? AtsrDevice { get; set; }

    [DataMember]
    public string? RpmPreviewDevice { get; set; }

    [DataMember]
    public string? PageLanguage { get; set; }

    // ATSR LED index for each RaceHub button slot, in ascending RaceHub button order.
    [DataMember]
    public int[]? ButtonLedIndices { get; set; }

    // ATSR indices for the four switch sides and the three rotary zones.
    [DataMember]
    public int[]? AuxLedIndices { get; set; }

    [DataMember]
    public string?[]? SwitchActiveColors { get; set; }

    [DataMember]
    public string?[]?[]? RotaryPositionColors { get; set; }

    [DataMember]
    public int TestButton { get; set; }

    [DataMember]
    public string? TestColor { get; set; }

    public uint ParsedTestColor { get; private set; }
    public int[] LedIndices { get; private set; } = null!;
    public uint?[]? ActiveSwitchColors { get; private set; }
    public uint?[]?[]? PositionColors { get; private set; }

    public static BridgeSettings Load(string path)
    {
        var serializer = new DataContractJsonSerializer(typeof(BridgeSettings));
        if (!File.Exists(path))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "{\n" +
                "  \"AtsrDevice\": \"\",\n" +
                "  \"ButtonLedIndices\": [0, 1, 2, 3, 4, 5, 6, 7, 8, 9],\n" +
                "  \"AuxLedIndices\": [10, 11, 12, 13, 14, 15, 16],\n" +
                "  \"TestButton\": 0,\n" +
                "  \"TestColor\": \"#004080\"\n" +
                "}\n");
        }

        using FileStream stream = File.OpenRead(path);
        var settings = (BridgeSettings?)serializer.ReadObject(stream)
            ?? throw new InvalidDataException("Expected a JSON settings object.");

        int[]? indices = settings.ButtonLedIndices;
        if (indices == null || indices.Length != ButtonFrame.ButtonCount ||
            Array.Exists(indices, index => index < -1))
            throw new InvalidDataException("ButtonLedIndices must contain 10 entries, each -1 or a zero-based ATSR LED index.");

        int auxCount = ButtonFrame.LedCount - ButtonFrame.ButtonCount;
        int[]? aux = settings.AuxLedIndices;
        if (aux != null && (aux.Length != auxCount || Array.Exists(aux, index => index < -1)))
            throw new InvalidDataException("AuxLedIndices must contain 7 entries, each -1 or a zero-based ATSR LED index.");
        int[] ledIndices = new int[ButtonFrame.LedCount];
        Array.Copy(indices, ledIndices, indices.Length);
        for (int i = 0; i < auxCount; i++)
            ledIndices[ButtonFrame.ButtonCount + i] = aux?[i] ?? -1;
        settings.LedIndices = ledIndices;

        settings.ActiveSwitchColors = ParseColors(settings.SwitchActiveColors, ButtonFrame.SwitchLedCount, "SwitchActiveColors");
        if (settings.RotaryPositionColors != null)
        {
            if (settings.RotaryPositionColors.Length != ButtonFrame.RotaryCount)
                throw new InvalidDataException("RotaryPositionColors must contain 3 rows, in left, right, bottom order.");

            settings.PositionColors = Array.ConvertAll(settings.RotaryPositionColors,
                row => ParseColors(row, ButtonFrame.RotaryPositions, "RotaryPositionColors row"));
        }

        if (settings.TestButton < 0 || settings.TestButton > ButtonFrame.LedCount)
            throw new InvalidDataException("TestButton must be 0 (ATSR) or an LED slot from 1 to 17.");

        if (settings.TestButton > 0)
        {
            if (!AtsrColors.TryParse(settings.TestColor, out uint testColor) || (testColor >> 24) != 255)
                throw new InvalidDataException("TestColor must be an opaque RGB color such as #004080.");
            settings.ParsedTestColor = testColor;
        }

        return settings;
    }

    public static void SaveLayouts(string path, string? device, string? rpmPreviewDevice)
    {
        UpdateFile(path, root =>
        {
            if (device != null)
                SetString(root, nameof(AtsrDevice), device);
            if (rpmPreviewDevice != null)
                SetString(root, nameof(RpmPreviewDevice), rpmPreviewDevice);
        });
    }

    public static void SavePageLanguage(string path, string language) =>
        UpdateFile(path, root => SetString(root, nameof(PageLanguage), language));

    private static void UpdateFile(string path, Action<XmlElement> update)
    {
        // Edit the JSON through its XML mapping to keep other fields, including unknown ones.
        var json = new XmlDocument { PreserveWhitespace = true };
        using (FileStream stream = File.OpenRead(path))
        using (XmlDictionaryReader reader = JsonReaderWriterFactory.CreateJsonReader(stream, XmlDictionaryReaderQuotas.Max))
            json.Load(reader);

        XmlElement? root = json.DocumentElement;
        if (root == null || root.GetAttribute("type") != "object")
            throw new InvalidDataException("Expected a JSON settings object.");

        update(root);

        string temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (XmlDictionaryWriter writer = JsonReaderWriterFactory.CreateJsonWriter(stream, Encoding.UTF8, false, true, "  "))
                root.WriteTo(writer);

            File.Replace(temporaryPath, path, null);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    private static void SetString(XmlElement root, string name, string value)
    {
        XmlElement choice = root.OwnerDocument!.CreateElement(name);
        choice.SetAttribute("type", "string");
        choice.InnerText = value;
        XmlElement? previous = root[name];
        if (previous != null)
            root.ReplaceChild(choice, previous);
        else
            root.PrependChild(choice);
    }

    private static uint?[]? ParseColors(string?[]? colors, int count, string name)
    {
        if (colors == null)
            return null;
        if (colors.Length != count)
            throw new InvalidDataException($"{name} must contain {count} colors or null entries.");

        var parsed = new uint?[count];
        for (int i = 0; i < count; i++)
        {
            if (colors[i] == null)
                continue;
            if (!AtsrColors.TryParse(colors[i], out uint color) || (color >> 24) != 255)
                throw new InvalidDataException($"{name} must use opaque RGB colors such as #004080 or null.");
            parsed[i] = color;
        }
        return parsed;
    }

    public void ApplyControlColors(byte[] packet, byte[] controls, double brightness)
    {
        for (int i = 0; i < ButtonFrame.SwitchLedCount; i++)
        {
            byte state = controls[ControlFrame.HeaderSize + i / 2];
            uint? color = ActiveSwitchColors?[i];
            if (state != ControlFrame.Unknown && (state & (1 << (i % 2))) != 0 && color.HasValue)
                SetFeedbackColor(packet, ButtonFrame.ButtonCount + i, color.Value, brightness);
        }

        for (int i = 0; i < ButtonFrame.RotaryCount; i++)
        {
            int position = controls[ControlFrame.RotaryOffset(i) + 1];
            if (position == ControlFrame.Unknown)
                continue;
            uint? color = PositionColors?[i]?[position];
            if (color.HasValue)
                SetFeedbackColor(packet, ButtonFrame.FirstRotary + i, color.Value, brightness);
        }
    }

    private void SetFeedbackColor(byte[] packet, int slot, uint color, double brightness)
    {
        if (LedIndices[slot] < 0)
            return;

        ButtonFrame.SetColor(packet, slot,
            (byte)Math.Round(((color >> 16) & 255) * brightness),
            (byte)Math.Round(((color >> 8) & 255) * brightness),
            (byte)Math.Round((color & 255) * brightness));
    }
}
