using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Configuration;

[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V12111, 7)]
[PacketVersion(EnumProtocolVersion.V1219, 7)]
[PacketVersion(EnumProtocolVersion.V1211, 7)]
[PacketVersion(EnumProtocolVersion.V1206, 7)]
[PacketVersion(EnumProtocolVersion.V1218, 7)]
public class ClientboundRegistryDataPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public string RegistryId { get; set; } = string.Empty;

    public Dictionary<string, Optional<NbtTag?>> Entries { get; set; } = [];

    public void Read(IByteBuffer buffer)
    {
        RegistryId = buffer.ReadString();
        Entries = buffer.ReadMap(_ => buffer.ReadString(),
            _ => buffer.ReadOptional(byteBuffer => buffer.ReadNbtTag(version)));
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(RegistryId);
        buffer.WriteMap(Entries, id => { buffer.WriteString(id); },
            data => { buffer.WriteOptional(data, d => { buffer.WriteNbtTag(d, version); }); });
    }

    public bool Handle(Connection connection)
        => false;
}
