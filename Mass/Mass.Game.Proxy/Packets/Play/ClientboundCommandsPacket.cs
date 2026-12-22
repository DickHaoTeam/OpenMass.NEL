using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Command;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1201, 16)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1211, 17)]
[PacketVersion(EnumProtocolVersion.V1206, 17)]
public class ClientboundCommandsPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public List<CommandNode> Nodes { get; set; } = [];

    public int RootIndex { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Nodes = buffer.ReadPrefixedArray(_ => buffer.ReadCommandNode(version));
        RootIndex = buffer.ReadVarInt();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(Nodes, node => { buffer.WriteCommandNode(node); });
        buffer.WriteVarInt(RootIndex);
    }

    public bool Handle(Connection connection)
        => false;
}
