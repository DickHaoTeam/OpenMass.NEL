using System;
using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V12111, 48)]
[PacketVersion(EnumProtocolVersion.V1211, 43)]
[PacketVersion(EnumProtocolVersion.V1206, 43)]
[PacketVersion(EnumProtocolVersion.V1201, 40)]
[PacketVersion(EnumProtocolVersion.V1181, 38)]
[PacketVersion(EnumProtocolVersion.V1122, 35)]
[PacketVersion(EnumProtocolVersion.V189, 1)]
[PacketVersion(EnumProtocolVersion.V1710, 1)]
public class ClientboundJoinGamePacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public int EntityId { get; set; }

    public byte Gamemode { get; set; }

    public int Dimension { get; set; }

    public byte Difficulty { get; set; }

    public int MaxPlayers { get; set; }

    public string LevelType { get; set; } = string.Empty;

    public bool ReducedDebugInfo { get; set; }

    public bool IsHardcore { get; set; }

    public byte PreviousGamemode { get; set; }

    public List<string> DimensionNames { get; set; } = [];

    public NbtTag? NbtDimensionCodec { get; set; }

    public NbtTag? NbtDimension { get; set; }

    public string DimensionName { get; set; } = string.Empty;

    public long HashedSeed { get; set; }

    public int ViewDistance { get; set; }

    public int SimulationDistance { get; set; }

    public bool EnableRespawnScreen { get; set; }

    public bool IsDebug { get; set; }

    public bool IsFlat { get; set; }

    public NbtTag? RegistryCodec { get; set; }

    public string DimensionType { get; set; } = string.Empty;

    public bool HasDeathLocation { get; set; }

    public string DeathDimensionName { get; set; } = string.Empty;

    public Position DeathLocation { get; set; }

    public int PortalCooldown { get; set; }

    public bool DoLimitedCrafting { get; set; }

    public bool EnforcesSecureChat { get; set; }

    public int DimensionTypeId { get; set; }

    public int SeaLevel { get; set; }

    public void Read(IByteBuffer buffer)
    {
        switch (version)
        {
            default:
                throw new NotSupportedException();
            case EnumProtocolVersion.V1710:
                EntityId = buffer.ReadInt();
                Gamemode = buffer.ReadByte();
                Dimension = buffer.ReadByte();
                Difficulty = buffer.ReadByte();
                MaxPlayers = buffer.ReadByte();
                LevelType = buffer.ReadString();
                break;
            case EnumProtocolVersion.V1201:
                EntityId = buffer.ReadInt();
                IsHardcore = buffer.ReadBoolean();
                Gamemode = buffer.ReadByte();
                PreviousGamemode = buffer.ReadByte();
                DimensionNames = buffer.ReadPrefixedArray(_ => buffer.ReadString());
                RegistryCodec = buffer.ReadNbtTag(version);
                DimensionType = buffer.ReadString();
                DimensionName = buffer.ReadString();
                HashedSeed = buffer.ReadLong();
                MaxPlayers = buffer.ReadVarInt();
                ViewDistance = buffer.ReadVarInt();
                SimulationDistance = buffer.ReadVarInt();
                ReducedDebugInfo = buffer.ReadBoolean();
                EnableRespawnScreen = buffer.ReadBoolean();
                IsDebug = buffer.ReadBoolean();
                IsFlat = buffer.ReadBoolean();
                HasDeathLocation = buffer.ReadBoolean();
                if (HasDeathLocation)
                {
                    DeathDimensionName = buffer.ReadString();
                    DeathLocation = buffer.ReadPosition();
                }

                PortalCooldown = buffer.ReadVarInt();
                break;
            case EnumProtocolVersion.V1206:
            case EnumProtocolVersion.V1211:
                EntityId = buffer.ReadInt();
                IsHardcore = buffer.ReadBoolean();
                DimensionNames = buffer.ReadPrefixedArray(_ => buffer.ReadString());
                MaxPlayers = buffer.ReadVarInt();
                ViewDistance = buffer.ReadVarInt();
                SimulationDistance = buffer.ReadVarInt();
                ReducedDebugInfo = buffer.ReadBoolean();
                EnableRespawnScreen = buffer.ReadBoolean();
                DoLimitedCrafting = buffer.ReadBoolean();
                DimensionType = buffer.ReadString();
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
                EnforcesSecureChat = buffer.ReadBoolean();
                break;
            case EnumProtocolVersion.V12111:
                EntityId = buffer.ReadInt();
                IsHardcore = buffer.ReadBoolean();
                DimensionNames = buffer.ReadPrefixedArray(_ => buffer.ReadString());
                MaxPlayers = buffer.ReadVarInt();
                ViewDistance = buffer.ReadVarInt();
                SimulationDistance = buffer.ReadVarInt();
                ReducedDebugInfo = buffer.ReadBoolean();
                EnableRespawnScreen = buffer.ReadBoolean();
                DoLimitedCrafting = buffer.ReadBoolean();
                DimensionTypeId = buffer.ReadVarInt();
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
                SeaLevel = buffer.ReadVarInt();
                EnforcesSecureChat = buffer.ReadBoolean();
                break;
            case EnumProtocolVersion.V1122:
                EntityId = buffer.ReadInt();
                Gamemode = buffer.ReadByte();
                Dimension = buffer.ReadInt();
                Difficulty = buffer.ReadByte();
                MaxPlayers = buffer.ReadByte();
                LevelType = buffer.ReadString();
                ReducedDebugInfo = buffer.ReadBoolean();
                break;
            case EnumProtocolVersion.V189:
                EntityId = buffer.ReadInt();
                Gamemode = buffer.ReadByte();
                Dimension = buffer.ReadByte();
                Difficulty = buffer.ReadByte();
                MaxPlayers = buffer.ReadByte();
                LevelType = buffer.ReadString();
                ReducedDebugInfo = buffer.ReadBoolean();
                break;
            case EnumProtocolVersion.V1181:
                EntityId = buffer.ReadInt();
                IsHardcore = buffer.ReadBoolean();
                Gamemode = buffer.ReadByte();
                PreviousGamemode = buffer.ReadByte();
                DimensionNames = buffer.ReadPrefixedArray(_ => buffer.ReadString());
                RegistryCodec = buffer.ReadNbtTag(version);
                NbtDimension = buffer.ReadNbtTag(version);
                DimensionName = buffer.ReadString();
                HashedSeed = buffer.ReadLong();
                MaxPlayers = buffer.ReadVarInt();
                ViewDistance = buffer.ReadVarInt();
                SimulationDistance = buffer.ReadVarInt();
                ReducedDebugInfo = buffer.ReadBoolean();
                EnableRespawnScreen = buffer.ReadBoolean();
                IsDebug = buffer.ReadBoolean();
                IsFlat = buffer.ReadBoolean();
                break;
        }
    }

    public void Write(IByteBuffer buffer)
    {
        switch (version)
        {
            default:
                throw new NotSupportedException();
            case EnumProtocolVersion.V12111:
                buffer.WriteInt(EntityId);
                buffer.WriteBoolean(IsHardcore);
                buffer.WritePrefixedArray(DimensionNames, n => { buffer.WriteString(n); });
                buffer.WriteVarInt(MaxPlayers);
                buffer.WriteVarInt(ViewDistance);
                buffer.WriteVarInt(SimulationDistance);
                buffer.WriteBoolean(ReducedDebugInfo);
                buffer.WriteBoolean(EnableRespawnScreen);
                buffer.WriteBoolean(DoLimitedCrafting);
                buffer.WriteVarInt(DimensionTypeId);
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
                buffer.WriteVarInt(SeaLevel);
                buffer.WriteBoolean(EnforcesSecureChat);
                break;
            case EnumProtocolVersion.V1122:
                buffer.WriteInt(EntityId);
                buffer.WriteByte(Gamemode);
                buffer.WriteInt(Dimension);
                buffer.WriteByte(Difficulty);
                buffer.WriteByte(MaxPlayers);
                buffer.WriteString(LevelType);
                buffer.WriteBoolean(ReducedDebugInfo);
                break;
            case EnumProtocolVersion.V189:
                buffer.WriteInt(EntityId);
                buffer.WriteByte(Gamemode);
                buffer.WriteByte(Dimension);
                buffer.WriteByte(Difficulty);
                buffer.WriteByte(MaxPlayers);
                buffer.WriteString(LevelType);
                buffer.WriteBoolean(ReducedDebugInfo);
                break;
            case EnumProtocolVersion.V1710:
                buffer.WriteInt(EntityId);
                buffer.WriteByte(Gamemode);
                buffer.WriteByte(Dimension);
                buffer.WriteByte(Difficulty);
                buffer.WriteByte(MaxPlayers);
                buffer.WriteString(LevelType);
                break;
            case EnumProtocolVersion.V1206:
            case EnumProtocolVersion.V1211:
                buffer.WriteInt(EntityId);
                buffer.WriteBoolean(IsHardcore);
                buffer.WritePrefixedArray(DimensionNames, n => { buffer.WriteString(n); });
                buffer.WriteVarInt(MaxPlayers);
                buffer.WriteVarInt(ViewDistance);
                buffer.WriteVarInt(SimulationDistance);
                buffer.WriteBoolean(ReducedDebugInfo);
                buffer.WriteBoolean(EnableRespawnScreen);
                buffer.WriteBoolean(DoLimitedCrafting);
                buffer.WriteString(DimensionType);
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
                buffer.WriteBoolean(EnforcesSecureChat);
                break;
            case EnumProtocolVersion.V1201:
                buffer.WriteInt(EntityId);
                buffer.WriteBoolean(IsHardcore);
                buffer.WriteByte(Gamemode);
                buffer.WriteByte(PreviousGamemode);
                buffer.WritePrefixedArray(DimensionNames, n => { buffer.WriteString(n); });
                buffer.WriteNbtTag(RegistryCodec, version);
                buffer.WriteString(DimensionType);
                buffer.WriteString(DimensionName);
                buffer.WriteLong(HashedSeed);
                buffer.WriteVarInt(MaxPlayers);
                buffer.WriteVarInt(ViewDistance);
                buffer.WriteVarInt(SimulationDistance);
                buffer.WriteBoolean(ReducedDebugInfo);
                buffer.WriteBoolean(EnableRespawnScreen);
                buffer.WriteBoolean(IsDebug);
                buffer.WriteBoolean(IsFlat);
                buffer.WriteBoolean(HasDeathLocation);
                if (HasDeathLocation)
                {
                    buffer.WriteString(DeathDimensionName);
                    buffer.WritePosition(DeathLocation);
                }

                buffer.WriteVarInt(PortalCooldown);
                break;
            case EnumProtocolVersion.V1181:
                buffer.WriteInt(EntityId);
                buffer.WriteBoolean(IsHardcore);
                buffer.WriteByte(Gamemode);
                buffer.WriteByte(PreviousGamemode);
                buffer.WritePrefixedArray(DimensionNames, n => { buffer.WriteString(n); });
                buffer.WriteNbtTag(NbtDimensionCodec, version);
                buffer.WriteNbtTag(NbtDimension, version);
                buffer.WriteString(DimensionName);
                buffer.WriteLong(HashedSeed);
                buffer.WriteVarInt(MaxPlayers);
                buffer.WriteVarInt(ViewDistance);
                buffer.WriteVarInt(SimulationDistance);
                buffer.WriteBoolean(ReducedDebugInfo);
                buffer.WriteBoolean(EnableRespawnScreen);
                buffer.WriteBoolean(IsDebug);
                buffer.WriteBoolean(IsFlat);
                break;
        }
    }

    public bool Handle(Connection connection)
        => false;
}
