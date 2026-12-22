using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Configuration;

[PacketVersion(EnumProtocolVersion.V1211, 12)]
[PacketVersion(EnumProtocolVersion.V1218, 12)]
[PacketVersion(EnumProtocolVersion.V1219, 12)]
[PacketVersion(EnumProtocolVersion.V12111, 12)]
[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1206, 12)]
public class ClientboundFeatureFlagsPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundFeatureFlagsPacket(EnumProtocolVersion version)
    {
    }

    public List<string> FeatureFlags { get; set; } = [];

    public void Read(IByteBuffer buffer) => FeatureFlags = buffer.ReadPrefixedArray(_ => buffer.ReadString());

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(FeatureFlags, featureFlag => { buffer.WriteString(featureFlag); });
    }

    public bool Handle(Connection connection)
        => false;
}
