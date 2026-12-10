using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace OpenRace;

[DataContract]
internal sealed class BridgeSettings
{
    [DataMember]
    public string? AtsrDevice { get; set; }

    // ATSR LED index for each RaceHub button slot, in ascending RaceHub button order.
    [DataMember]
    public int[]? ButtonLedIndices { get; set; }

    [DataMember]
    public int TestButton { get; set; }

    [DataMember]
    public string? TestColor { get; set; }

    public uint ParsedTestColor { get; private set; }

    public static BridgeSettings Load(string path)
    {
        var serializer = new DataContractJsonSerializer(typeof(BridgeSettings));
        if (!File.Exists(path))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "{\n" +
                "  \"AtsrDevice\": \"\",\n" +
                "  \"ButtonLedIndices\": [0, 1, 2, 3, 4, 5, 6, 7, 8, 9],\n" +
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

        if (settings.TestButton < 0 || settings.TestButton > ButtonFrame.ButtonCount)
            throw new InvalidDataException("TestButton must be 0 (ATSR) or a button slot from 1 to 10.");

        if (settings.TestButton > 0)
        {
            if (!AtsrColors.TryParse(settings.TestColor, out uint testColor) || (testColor >> 24) != 255)
                throw new InvalidDataException("TestColor must be an opaque RGB color such as #004080.");
            settings.ParsedTestColor = testColor;
        }

        settings.AtsrDevice = settings.AtsrDevice?.Trim();
        return settings;
    }
}
