using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Configuration;

[PacketVersion(EnumProtocolVersion.V1219, 0)]
[PacketVersion(EnumProtocolVersion.V12111, 0)]
[PacketVersion(EnumProtocolVersion.V1211, 0)]
[PacketVersion(EnumProtocolVersion.V1206, 0)]
[PacketVersion(EnumProtocolVersion.V1218, 0)]
[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Serverbound)]
public class ServerboundClientInformationPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public string Locale { get; set; } = string.Empty;

    public byte ViewDistance { get; set; }

    public int ChatMode { get; set; }

    public bool ChatColors { get; set; }

    public byte DisplayedSkinParts { get; set; }

    public int MainHand { get; set; }

    public bool EnableTextFiltering { get; set; }

    public bool AllowServerListings { get; set; }

    public int ParticleStatus { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Locale = buffer.ReadString(16);
        ViewDistance = buffer.ReadByte();
        ChatMode = buffer.ReadVarInt();
        ChatColors = buffer.ReadBoolean();
        DisplayedSkinParts = buffer.ReadByte();
        MainHand = buffer.ReadVarInt();
        EnableTextFiltering = buffer.ReadBoolean();
        AllowServerListings = buffer.ReadBoolean();
        if (version >= EnumProtocolVersion.V1218) ParticleStatus = buffer.ReadVarInt();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Locale, 16);
        buffer.WriteByte(ViewDistance);
        buffer.WriteVarInt(ChatMode);
        buffer.WriteBoolean(ChatColors);
        buffer.WriteByte(DisplayedSkinParts);
        buffer.WriteVarInt(MainHand);
        buffer.WriteBoolean(EnableTextFiltering);
        buffer.WriteBoolean(AllowServerListings);
        if (version >= EnumProtocolVersion.V1218) buffer.WriteVarInt(ParticleStatus);
    }

    public bool Handle(Connection connection)
        => false;
}
