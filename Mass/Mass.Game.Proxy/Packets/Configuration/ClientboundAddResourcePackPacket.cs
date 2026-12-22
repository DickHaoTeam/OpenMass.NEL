using System;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Configuration;

[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1206, 9)]
[PacketVersion(EnumProtocolVersion.V1211, 9)]
[PacketVersion(EnumProtocolVersion.V1218, 9)]
[PacketVersion(EnumProtocolVersion.V1219, 9)]
[PacketVersion(EnumProtocolVersion.V12111, 9)]
public class ClientboundAddResourcePackPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public Guid Uuid { get; set; }

    public string Url { get; set; } = string.Empty;

    public string Hash { get; set; } = string.Empty;

    public bool Forced { get; set; }

    public Optional<NbtTag?> PromptMessage { get; set; } = Optional<NbtTag?>.Empty();

    public void Read(IByteBuffer buffer)
    {
        Uuid = buffer.ReadUuid(version);
        Url = buffer.ReadString();
        Hash = buffer.ReadString(40);
        Forced = buffer.ReadBoolean();
        PromptMessage = buffer.ReadOptional(_ => buffer.ReadNbtTag(version));
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteUuid(Uuid, version);
        buffer.WriteString(Url);
        buffer.WriteString(Hash, 40);
        buffer.WriteBoolean(Forced);
        buffer.WriteOptional(PromptMessage, tag => { buffer.WriteNbtTag(tag, version); });
    }

    public bool Handle(Connection connection)
        => false;
}
