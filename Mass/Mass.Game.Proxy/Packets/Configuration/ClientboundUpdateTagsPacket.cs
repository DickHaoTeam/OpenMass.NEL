using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Configuration;

[PacketVersion(EnumProtocolVersion.V12111, 13)]
[PacketVersion(EnumProtocolVersion.V1219, 13)]
[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1211, 13)]
[PacketVersion(EnumProtocolVersion.V1206, 13)]
[PacketVersion(EnumProtocolVersion.V1218, 13)]
public class ClientboundUpdateTagsPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundUpdateTagsPacket(EnumProtocolVersion version)
    {
    }

    public Dictionary<string, Dictionary<string, List<int>>> Tags { get; set; } = [];

    public void Read(IByteBuffer buffer) => Tags = buffer.ReadMap(_ => buffer.ReadString(),
        _ => buffer.ReadMap(byteBuffer => buffer.ReadString(),
            byteBuffer => buffer.ReadPrefixedArray(byteBuffer2 => buffer.ReadVarInt())));

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteMap(Tags, key => { buffer.WriteString(key); },
            dictionary =>
            {
                buffer.WriteMap(dictionary, name => { buffer.WriteString(name); },
                    ids => { buffer.WritePrefixedArray(ids, id => { buffer.WriteVarInt(id); }); });
            });
    }

    public bool Handle(Connection connection)
        => false;
}
