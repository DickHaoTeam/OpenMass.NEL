using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1201, 49)]
[PacketVersion(EnumProtocolVersion.V1206, 56)]
[PacketVersion(EnumProtocolVersion.V1211, 56)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Serverbound)]
public class ServerboundUseItemOnPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ServerboundUseItemOnPacket(EnumProtocolVersion version)
    {
    }

    public int Hand { get; set; }

    public Position Location { get; set; }

    public int Face { get; set; }

    public float CursorPositionX { get; set; }

    public float CursorPositionY { get; set; }

    public float CursorPositionZ { get; set; }

    public bool InsideBlock { get; set; }

    public int Sequence { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Hand = buffer.ReadVarInt();
        Location = buffer.ReadPosition();
        Face = buffer.ReadVarInt();
        CursorPositionX = buffer.ReadFloat();
        CursorPositionY = buffer.ReadFloat();
        CursorPositionZ = buffer.ReadFloat();
        InsideBlock = buffer.ReadBoolean();
        Sequence = buffer.ReadVarInt();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(Hand);
        buffer.WritePosition(Location);
        buffer.WriteVarInt(Face);
        buffer.WriteFloat(CursorPositionX);
        buffer.WriteFloat(CursorPositionY);
        buffer.WriteFloat(CursorPositionZ);
        buffer.WriteBoolean(InsideBlock);
        buffer.WriteVarInt(Sequence);
    }

    public bool Handle(Connection connection)
        => false;
}
