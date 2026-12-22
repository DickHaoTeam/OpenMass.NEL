using System;
using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Item;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Login;

[Packet(EnumConnectionState.Login, EnumPacketDirection.Clientbound)]
[PacketAllVersion(2)]
public class ClientboundLoginSuccessPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public Guid Uuid { get; set; }

    public string Name { get; set; } = string.Empty;

    public List<SignedProperty> Properties { get; set; } = [];

    public bool StrictErrorHandling { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Uuid = buffer.ReadUuid(version);
        Name = buffer.ReadString(16);
        if (version >= EnumProtocolVersion.V1201)
            Properties = buffer.ReadPrefixedArray(_ => buffer.ReadSignedProperty());
        if (version >= EnumProtocolVersion.V1206 && version <= EnumProtocolVersion.V1211)
            StrictErrorHandling = buffer.ReadBoolean();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteUuid(Uuid, version);
        buffer.WriteString(Name);
        if (version >= EnumProtocolVersion.V1201)
            buffer.WritePrefixedArray(Properties, property => { buffer.WriteSignedProperty(property); });
        if (version >= EnumProtocolVersion.V1206 && version <= EnumProtocolVersion.V1211)
            buffer.WriteBoolean(StrictErrorHandling);
    }

    public bool Handle(Connection connection)
    {
        connection.Minecraft.Uuid = Uuid;
        if (connection.Version < EnumProtocolVersion.V1206) connection.State = EnumConnectionState.Play;
        return false;
    }
}
