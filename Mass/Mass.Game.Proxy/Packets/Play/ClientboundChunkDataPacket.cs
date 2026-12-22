using System.Collections.Generic;
using System.IO;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Item;
using Mass.Game.Proxy.Network.Nbt;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1122, 32)]
[PacketVersion(EnumProtocolVersion.V189, 33)]
[PacketVersion(EnumProtocolVersion.V1710, 33)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1181, 34)]
[PacketVersion(EnumProtocolVersion.V1201, 36)]
[PacketVersion(EnumProtocolVersion.V1206, 39)]
[PacketVersion(EnumProtocolVersion.V1211, 39)]
[PacketVersion(EnumProtocolVersion.V12111, 44)]
public class ClientboundChunkDataPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public int ChunkX { get; set; }

    public int ChunkZ { get; set; }

    public NbtTag? Heightmaps { get; set; }

    public Dictionary<int, List<long>> HeightmapsByType { get; set; } = [];

    public byte[] Data { get; set; } = [];

    public List<BlockEntity> BlockEntities { get; set; } = [];

    public List<long> SkyLightMask { get; set; } = [];

    public List<long> BlockLightMask { get; set; } = [];

    public List<long> EmptySkyLightMask { get; set; } = [];

    public List<long> EmptyBlockLightMask { get; set; } = [];

    public List<byte[]> SkyLights { get; set; } = [];

    public List<byte[]> BlockLights { get; set; } = [];

    public void Read(IByteBuffer buffer)
    {
        var enumProtocolVersion = version;
        if ((uint)(enumProtocolVersion - 766) <= 1u || enumProtocolVersion == EnumProtocolVersion.V12111)
        {
            ChunkX = buffer.ReadInt();
            ChunkZ = buffer.ReadInt();
            if (version != EnumProtocolVersion.V12111)
            {
                Heightmaps = buffer.ReadNbtTag(version);
                Data = buffer.ReadAsBytes(version);
            }
            else
            {
                HeightmapsByType = buffer.ReadMap(b => b.ReadVarInt(), b => b.ReadPrefixedArray(v => v.ReadLong()));
                Data = ReadSizedBytes(buffer, 2097152);
            }

            BlockEntities = buffer.ReadPrefixedArray(_ => buffer.ReadBlockEntity(version));
            SkyLightMask = buffer.ReadPrefixedArray(_ => buffer.ReadLong());
            BlockLightMask = buffer.ReadPrefixedArray(_ => buffer.ReadLong());
            EmptySkyLightMask = buffer.ReadPrefixedArray(_ => buffer.ReadLong());
            EmptyBlockLightMask = buffer.ReadPrefixedArray(_ => buffer.ReadLong());
            SkyLights = buffer.ReadPrefixedArray(ReadLightLayer);
            BlockLights = buffer.ReadPrefixedArray(ReadLightLayer);
        }
        else
        {
            Data = buffer.ReadAsBytes(buffer.ReadableBytes);
        }
    }

    public void Write(IByteBuffer buffer)
    {
        var enumProtocolVersion = version;
        if ((uint)(enumProtocolVersion - 766) <= 1u || enumProtocolVersion == EnumProtocolVersion.V12111)
        {
            buffer.WriteInt(ChunkX);
            buffer.WriteInt(ChunkZ);
            if (version == EnumProtocolVersion.V12111)
                buffer.WriteMap(HeightmapsByType, id => { buffer.WriteVarInt(id); },
                    heights => { buffer.WritePrefixedArray(heights, value => { buffer.WriteLong(value); }); });
            else
                buffer.WriteNbtTag(Heightmaps, version);
            buffer.WriteAsBytes(Data, version);
            buffer.WritePrefixedArray(BlockEntities, blockEntity => { buffer.WriteBlockEntity(blockEntity, version); });
            buffer.WritePrefixedArray(SkyLightMask, skyLight => { buffer.WriteLong(skyLight); });
            buffer.WritePrefixedArray(BlockLightMask, blockLight => { buffer.WriteLong(blockLight); });
            buffer.WritePrefixedArray(EmptySkyLightMask, emptySkyLight => { buffer.WriteLong(emptySkyLight); });
            buffer.WritePrefixedArray(EmptyBlockLightMask, emptyBlockLight => { buffer.WriteLong(emptyBlockLight); });
            buffer.WritePrefixedArray(SkyLights, skyLight => { buffer.WriteAsBytes(skyLight, version); });
            buffer.WritePrefixedArray(BlockLights, blockLight => { buffer.WriteAsBytes(blockLight, version); });
        }
        else
        {
            buffer.WriteBytes(Data);
            Data = [];
        }
    }

    public bool Handle(Connection connection)
        => false;

    private byte[] ReadLightLayer(IByteBuffer buffer)
    {
        if (version != EnumProtocolVersion.V12111) return buffer.ReadAsBytes(version);
        return ReadSizedBytes(buffer, 2048);
    }

    private static byte[] ReadSizedBytes(IByteBuffer buffer, int maxLength)
    {
        var num = buffer.ReadVarInt();
        if (num < 0 || num > maxLength)
            throw new InvalidDataException($"Invalid chunk array length {num} (maximum {maxLength}).");
        return buffer.ReadAsBytes(num);
    }
}
