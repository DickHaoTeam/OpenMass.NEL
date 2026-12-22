using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.FakeForge.FmlHandshake.Messages;

public class ModIdData : FmlHandshakeMessage
{
    public List<RegistryData.IdEntity> Mapping { get; set; } = [];

    public List<string> BlockSubstitutions { get; set; } = [];

    public List<string> ItemSubstitutions { get; set; } = [];

    public override void Read(IByteBuffer buffer)
    {
        var num = buffer.ReadVarInt();
        for (var i = 0; i < num; i++) Mapping.Add(new RegistryData.IdEntity(buffer.ReadString(), buffer.ReadVarInt()));
        var num2 = buffer.ReadVarInt();
        for (var j = 0; j < num2; j++) BlockSubstitutions.Add(buffer.ReadString());
        var num3 = buffer.ReadVarInt();
        for (var k = 0; k < num3; k++) ItemSubstitutions.Add(buffer.ReadString());
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(Mapping.Count);
        foreach (var item in Mapping)
        {
            buffer.WriteString(item.Name);
            buffer.WriteVarInt(item.Id);
        }

        buffer.WriteVarInt(BlockSubstitutions.Count);
        foreach (var blockSubstitution in BlockSubstitutions) buffer.WriteString(blockSubstitution);
        buffer.WriteVarInt(ItemSubstitutions.Count);
        foreach (var itemSubstitution in ItemSubstitutions) buffer.WriteString(itemSubstitution);
    }
}
