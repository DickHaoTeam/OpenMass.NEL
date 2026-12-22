using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.FakeForge.FmlHandshake.Messages;

public class RegistryData : FmlHandshakeMessage
{
    public bool HasMore { get; set; }

    public string Name { get; set; } = string.Empty;

    public List<IdEntity> Ids { get; set; } = [];

    public List<string> Substitutions { get; set; } = [];

    public List<string> Dummies { get; set; } = [];

    public override void Read(IByteBuffer buffer)
    {
        HasMore = buffer.ReadBoolean();
        Name = buffer.ReadString();
        var num = buffer.ReadVarInt();
        for (var i = 0; i < num; i++) Ids.Add(new IdEntity(buffer.ReadString(), buffer.ReadVarInt()));
        var num2 = buffer.ReadVarInt();
        for (var j = 0; j < num2; j++) Substitutions.Add(buffer.ReadString());
        var num3 = buffer.ReadVarInt();
        for (var k = 0; k < num3; k++) Dummies.Add(buffer.ReadString());
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteBoolean(HasMore);
        buffer.WriteString(Name);
        buffer.WriteVarInt(Ids.Count);
        foreach (var id in Ids)
        {
            buffer.WriteString(id.Name);
            buffer.WriteVarInt(id.Id);
        }

        buffer.WriteVarInt(Substitutions.Count);
        foreach (var substitution in Substitutions) buffer.WriteString(substitution);
        buffer.WriteVarInt(Dummies.Count);
        foreach (var dummy in Dummies) buffer.WriteString(dummy);
    }

    public class IdEntity(string name, int id)
    {
        public int Id = id;
        public string Name = name;
    }
}
