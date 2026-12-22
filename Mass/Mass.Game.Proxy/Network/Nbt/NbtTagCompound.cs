using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using DotNetty.Buffers;

namespace Mass.Game.Proxy.Network.Nbt;

public partial class NbtTagCompound : NbtTag
{
    public Dictionary<string, NbtTag> TagDictionary { get; set; } = [];

    public override void ReadFromBuffer(IByteBuffer buffer)
    {
        TagDictionary.Clear();
        byte id;
        while ((id = buffer.ReadByte()) != 0)
        {
            var key = buffer.ReadNbtString();
            var nbtTag = CreateById(id);
            nbtTag.ReadFromBuffer(buffer);
            TagDictionary[key] = nbtTag;
        }
    }

    public override void WriteToBuffer(IByteBuffer buffer)
    {
        foreach (var item in TagDictionary)
        {
            var id = item.Value.GetId();
            buffer.WriteByte(id);
            if (id != 0)
            {
                buffer.WriteNbtString(item.Key);
                item.Value.WriteToBuffer(buffer);
            }
        }

        buffer.WriteByte(0);
    }

    public override string ToJson() => "{" + string.Join(',',
        TagDictionary.Select(kvp => JsonSerializer.Serialize(kvp.Key) + ":" + kvp.Value.ToJson())) + "}";

    public override string ToString() => "{" + string.Join(',',
        TagDictionary.Select(kvp =>
            $"{(SimpleValue().IsMatch(kvp.Key) ? kvp.Key : NbtTagString.QuoteAndEscape(kvp.Key))}:{kvp.Value}")) + "}";

    [GeneratedRegex("[A-Za-z0-9._+-]+")]
    private static partial Regex SimpleValue();
}
