using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mass.Common.Helpers;
using Mass.Domain.Desktop.ValueObjects;

namespace Mass.Domain.Desktop.Converters;

public class GameVersionNameConverter : JsonConverter<EnumGameVersion>
{
    private readonly BiDictionary<string, EnumGameVersion> _versionNameDictionary = new()
    {
        {
            "",
            EnumGameVersion.None
        },
        {
            "100.0.0",
            EnumGameVersion.V_CPP
        },
        {
            "200.0.0",
            EnumGameVersion.V_RTX
        },
        {
            "1.7.10",
            EnumGameVersion.V_1_7_10
        },
        {
            "1.10.2",
            EnumGameVersion.V_1_10_2
        },
        {
            "1.8",
            EnumGameVersion.V_1_8
        },
        {
            "1.11.2",
            EnumGameVersion.V_1_11_2
        },
        {
            "1.8.8",
            EnumGameVersion.V_1_8_8
        },
        {
            "1.8.9",
            EnumGameVersion.V_1_8_9
        },
        {
            "1.9.4",
            EnumGameVersion.V_1_9_4
        },
        {
            "1.6.4",
            EnumGameVersion.V_1_6_4
        },
        {
            "1.7.2",
            EnumGameVersion.V_1_7_2
        },
        {
            "1.12",
            EnumGameVersion.V_1_12
        },
        {
            "1.12.2",
            EnumGameVersion.V_1_12_2
        },
        {
            "1.13.2",
            EnumGameVersion.V_1_13_2
        },
        {
            "1.14.3",
            EnumGameVersion.V_1_14_3
        },
        {
            "1.15",
            EnumGameVersion.V_1_15
        },
        {
            "1.16",
            EnumGameVersion.V_1_16
        },
        {
            "1.18",
            EnumGameVersion.V_1_18
        },
        {
            "1.19.2",
            EnumGameVersion.V_1_19_2
        },
        {
            "1.20",
            EnumGameVersion.V_1_20
        },
        {
            "1.20.6",
            EnumGameVersion.V_1_20_6
        },
        {
            "1.21",
            EnumGameVersion.V_1_21
        },
        {
            "1.21.8",
            EnumGameVersion.V_1_21_8
        },
        {
            "1.21.10",
            EnumGameVersion.V_1_21_10
        },
        {
            "1.21.11",
            EnumGameVersion.V_1_21_11
        }
    };

    public override EnumGameVersion Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
 => _versionNameDictionary.GetValueOrDefault(reader.GetString() ?? "", EnumGameVersion.None);

    public override void Write(Utf8JsonWriter writer, EnumGameVersion value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(_versionNameDictionary.GetKeyOrDefault(value));
    }
}
