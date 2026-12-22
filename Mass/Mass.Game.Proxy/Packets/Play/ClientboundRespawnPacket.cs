using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1710, 7)]
[PacketVersion(EnumProtocolVersion.V1201, 65)]
[PacketVersion(EnumProtocolVersion.V189, 7)]
[PacketVersion(EnumProtocolVersion.V1122, 53)]
[PacketVersion(EnumProtocolVersion.V1181, 61)]
[PacketVersion(EnumProtocolVersion.V1211, 71)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1206, 71)]
public class ClientboundRespawnPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public int Dimension { get; set; }

    public byte Difficulty { get; set; }

    public byte Gamemode { get; set; }

    public string LevelType { get; set; } = string.Empty;

    public NbtTag? NbtDimension { get; set; }

    public string DimensionName { get; set; } = string.Empty;

    public long HashedSeed { get; set; }

    public byte PreviousGamemode { get; set; }

    public bool IsDebug { get; set; }

    public bool IsFlat { get; set; }

    public bool CopyMetadata { get; set; }

    public string DimensionType { get; set; } = string.Empty;

    public byte DataKept { get; set; }

    public bool HasDeathLocation { get; set; }

    public string DeathDimensionName { get; set; } = string.Empty;

    public Position DeathLocation { get; set; }

    public int PortalCooldown { get; set; }

    public void Read(IByteBuffer buffer)
    {
        switch (version)
        {
            case EnumProtocolVersion.V1206:
            case EnumProtocolVersion.V1211:
                Dimension = buffer.ReadVarInt();
                DimensionName = buffer.ReadString();
                HashedSeed = buffer.ReadLong();
                Gamemode = buffer.ReadByte();
                PreviousGamemode = buffer.ReadByte();
                IsDebug = buffer.ReadBoolean();
                IsFlat = buffer.ReadBoolean();
                HasDeathLocation = buffer.ReadBoolean();
                if (HasDeathLocation)
                {
                    DeathDimensionName = buffer.ReadString();
                    DeathLocation = buffer.ReadPosition();
                }

                PortalCooldown = buffer.ReadVarInt();
                DataKept = buffer.ReadByte();
                break;
            case EnumProtocolVersion.V1181:
                NbtDimension = buffer.ReadNbtTag(version);
                DimensionName = buffer.ReadString();
                HashedSeed = buffer.ReadLong();
                Gamemode = buffer.ReadByte();
                PreviousGamemode = buffer.ReadByte();
                IsDebug = buffer.ReadBoolean();
                IsFlat = buffer.ReadBoolean();
                CopyMetadata = buffer.ReadBoolean();
                break;
            case EnumProtocolVersion.V1710:
            case EnumProtocolVersion.V189:
            case EnumProtocolVersion.V1122:
                Dimension = buffer.ReadInt();
                Difficulty = buffer.ReadByte();
                Gamemode = buffer.ReadByte();
                LevelType = buffer.ReadString(16);
                break;
            case EnumProtocolVersion.V1201:
                DimensionType = buffer.ReadString();
                DimensionName = buffer.ReadString();
                HashedSeed = buffer.ReadLong();
                Gamemode = buffer.ReadByte();
                PreviousGamemode = buffer.ReadByte();
                IsDebug = buffer.ReadBoolean();
                IsFlat = buffer.ReadBoolean();
                DataKept = buffer.ReadByte();
                HasDeathLocation = buffer.ReadBoolean();
                if (HasDeathLocation)
                {
                    DeathDimensionName = buffer.ReadString();
                    DeathLocation = buffer.ReadPosition();
                }

                PortalCooldown = buffer.ReadVarInt();
                break;
        }
    }

    public void Write(IByteBuffer buffer)
    {
        switch (version)
        {
            case EnumProtocolVersion.V1181:
                buffer.WriteNbtTag(NbtDimension, version);
                buffer.WriteString(DimensionName);
                buffer.WriteLong(HashedSeed);
                buffer.WriteByte(Gamemode);
                buffer.WriteByte(PreviousGamemode);
                buffer.WriteBoolean(IsDebug);
                buffer.WriteBoolean(IsFlat);
                buffer.WriteBoolean(CopyMetadata);
                break;
            case EnumProtocolVersion.V1710:
            case EnumProtocolVersion.V189:
            case EnumProtocolVersion.V1122:
                buffer.WriteInt(Dimension);
                buffer.WriteByte(Difficulty);
                buffer.WriteByte(Gamemode);
                buffer.WriteString(LevelType, 16);
                break;
            case EnumProtocolVersion.V1206:
            case EnumProtocolVersion.V1211:
                buffer.WriteVarInt(Dimension);
                buffer.WriteString(DimensionName);
                buffer.WriteLong(HashedSeed);
                buffer.WriteByte(Gamemode);
                buffer.WriteByte(PreviousGamemode);
                buffer.WriteBoolean(IsDebug);
                buffer.WriteBoolean(IsFlat);
                buffer.WriteBoolean(HasDeathLocation);
                if (HasDeathLocation)
                {
                    buffer.WriteString(DeathDimensionName);
                    buffer.WritePosition(DeathLocation);
                }

                buffer.WriteVarInt(PortalCooldown);
                buffer.WriteVarInt(DataKept);
                break;
            case EnumProtocolVersion.V1201:
                buffer.WriteString(DimensionType);
                buffer.WriteString(DimensionName);
                buffer.WriteLong(HashedSeed);
                buffer.WriteByte(Gamemode);
                buffer.WriteByte(PreviousGamemode);
                buffer.WriteBoolean(IsDebug);
                buffer.WriteBoolean(IsFlat);
                buffer.WriteByte(DataKept);
                buffer.WriteBoolean(HasDeathLocation);
                if (HasDeathLocation)
                {
                    buffer.WriteString(DeathDimensionName);
                    buffer.WritePosition(DeathLocation);
                }

                buffer.WriteVarInt(PortalCooldown);
                break;
        }
    }

    public bool Handle(Connection connection)
        => false;
}
