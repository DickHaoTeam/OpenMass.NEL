using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.FakeForge.FmlHandshake.Messages;

public class ModList : FmlHandshakeMessage
{
    public ModList()
    {
    }

    public ModList(List<FmlMod> mods)
    {
        Mods = mods;
    }

    public List<FmlMod> Mods { get; set; } = [];

    public override void Read(IByteBuffer buffer)
    {
        var num = buffer.ReadVarInt();
        for (var i = 0; i < num; i++) Mods.Add(new FmlMod(buffer.ReadString(), buffer.ReadString()));
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(Mods.Count);
        foreach (var mod in Mods)
        {
            buffer.WriteString(mod.ModName);
            buffer.WriteString(mod.ModVersion);
        }
    }
}
