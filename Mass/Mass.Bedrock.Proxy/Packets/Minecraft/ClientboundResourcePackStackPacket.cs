using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Minecraft;
using Mass.Bedrock.Proxy.Network;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft;

[Packet(EnumPacketDirection.Clientbound, 7u)]
public class ClientboundResourcePackStackPacket : PacketBase
{
    public bool MustAccept { get; set; }

    public List<PackEntry> ResourcePacks { get; set; } = [];

    public List<PackEntry> BehaviorPacks { get; set; } = [];

    public string GameVersion { get; set; } = string.Empty;

    public List<Experiment> Experiments { get; set; } = [];

    public bool ExperimentsPreviouslyUsed { get; set; }

    public bool HasEditorPacks { get; set; }

    public override void Read(IByteBuffer buffer)
    {
        MustAccept = buffer.ReadBoolean();
        var num = buffer.ReadUnsignedVarInt32();
        for (var i = 0; i < num; i++)
        {
            BehaviorPacks.Add(buffer.ReadPackEntry());
        }
        var num2 = buffer.ReadUnsignedVarInt32();
        for (var j = 0; j < num2; j++)
        {
            ResourcePacks.Add(buffer.ReadPackEntry());
        }
        GameVersion = buffer.ReadString();
        var num3 = buffer.ReadIntLE();
        for (var k = 0; k < num3; k++)
        {
            Experiments.Add(buffer.ReadExperiment());
        }
        ExperimentsPreviouslyUsed = buffer.ReadBoolean();
        HasEditorPacks = buffer.ReadBoolean();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteBoolean(MustAccept);
        buffer.WriteUnsignedVarInt32((uint)BehaviorPacks.Count);
        foreach (PackEntry behaviorPack in BehaviorPacks)
        {
            buffer.WritePackEntry(behaviorPack);
        }
        buffer.WriteUnsignedVarInt32((uint)ResourcePacks.Count);
        foreach (PackEntry resourcePack in ResourcePacks)
        {
            buffer.WritePackEntry(resourcePack);
        }
        buffer.WriteString(GameVersion);
        buffer.WriteIntLE(Experiments.Count);
        foreach (Experiment experiment in Experiments)
        {
            buffer.WriteExperiment(experiment);
        }
        buffer.WriteBoolean(ExperimentsPreviouslyUsed);
        buffer.WriteBoolean(HasEditorPacks);
    }

    public override bool Handle(Connection connection)
 => false;
}
