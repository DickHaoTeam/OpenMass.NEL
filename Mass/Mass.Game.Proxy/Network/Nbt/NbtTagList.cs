using System.Collections.Generic;
using System.Linq;
using DotNetty.Buffers;
using DotNetty.Codecs;

namespace Mass.Game.Proxy.Network.Nbt;

public class NbtTagList : NbtTag
{
    public List<NbtTag> TagList { get; set; } = [];

    public byte TagType { get; set; }

    public override void ReadFromBuffer(IByteBuffer buffer)
    {
        TagType = buffer.ReadByte();
        var num = buffer.ReadInt();
        if (TagType != 0 || num <= 0)
        {
            TagList = [with(num)];
            for (var i = 0; i < num; i++)
            {
                var nbtTag = CreateById(TagType);
                nbtTag.ReadFromBuffer(buffer);
                TagList.Add(nbtTag);
            }

            return;
        }

        throw new DecoderException("Missing type on ListTag");
    }

    public override void WriteToBuffer(IByteBuffer buffer)
    {
        TagType = (byte)(TagList.Count != 0 ? TagList.First().GetId() : 0);
        buffer.WriteByte(TagType);
        buffer.WriteInt(TagList.Count);
        foreach (var tag in TagList) tag.WriteToBuffer(buffer);
    }

    public override string ToJson()
        => "[" + string.Join(',', TagList.Select(t => t.ToJson())) + "]";

    public override string ToString()
        => "[" + string.Join(',', TagList) + "]";
}
