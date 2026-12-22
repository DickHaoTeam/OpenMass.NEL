using System;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Nbt;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1710, 45)]
[PacketVersion(EnumProtocolVersion.V189, 45)]
[PacketVersion(EnumProtocolVersion.V1122, 19)]
[PacketVersion(EnumProtocolVersion.V1201, 48)]
[PacketVersion(EnumProtocolVersion.V1206, 51)]
[PacketVersion(EnumProtocolVersion.V1211, 51)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1181, 46)]
public class ClientboundOpenWindowPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public int WindowId { get; set; }

    public int WindowType { get; set; }

    public string WindowTypeString { get; set; } = string.Empty;

    public string WindowTitle { get; set; } = string.Empty;

    public NbtTag? NbtWindowTitle { get; set; }

    public byte NumberOfSlots { get; set; }

    public bool UseProvidedWindowTitle { get; set; }

    public int EntityId { get; set; }

    public void Read(IByteBuffer buffer)
    {
        switch (version)
        {
            default:
                throw new NotSupportedException();
            case EnumProtocolVersion.V1710:
                WindowId = buffer.ReadByte();
                WindowType = buffer.ReadByte();
                WindowTitle = buffer.ReadString();
                NumberOfSlots = buffer.ReadByte();
                UseProvidedWindowTitle = buffer.ReadBoolean();
                if (WindowType == 11) EntityId = buffer.ReadInt();
                break;
            case EnumProtocolVersion.V1181:
            case EnumProtocolVersion.V1201:
                WindowId = buffer.ReadVarInt();
                WindowType = buffer.ReadVarInt();
                WindowTitle = buffer.ReadString();
                break;
            case EnumProtocolVersion.V189:
            case EnumProtocolVersion.V1122:
                WindowId = buffer.ReadByte();
                WindowTypeString = buffer.ReadString();
                WindowTitle = buffer.ReadString();
                NumberOfSlots = buffer.ReadByte();
                if (WindowTypeString.Contains("horse", StringComparison.OrdinalIgnoreCase)) EntityId = buffer.ReadInt();
                break;
            case EnumProtocolVersion.V1206:
            case EnumProtocolVersion.V1211:
                WindowId = buffer.ReadVarInt();
                WindowType = buffer.ReadVarInt();
                NbtWindowTitle = buffer.ReadNbtTag(version);
                break;
        }
    }

    public void Write(IByteBuffer buffer)
    {
        switch (version)
        {
            case EnumProtocolVersion.V1710:
                buffer.WriteByte(WindowId);
                buffer.WriteByte(WindowType);
                buffer.WriteString(WindowTitle);
                buffer.WriteByte(NumberOfSlots);
                buffer.WriteBoolean(UseProvidedWindowTitle);
                if (WindowType == 11) buffer.WriteInt(EntityId);
                break;
            default:
                throw new NotSupportedException();
            case EnumProtocolVersion.V189:
            case EnumProtocolVersion.V1122:
                buffer.WriteByte(WindowId);
                buffer.WriteString(WindowTypeString);
                buffer.WriteString(WindowTitle);
                buffer.WriteByte(NumberOfSlots);
                if (WindowTypeString.Contains("horse", StringComparison.OrdinalIgnoreCase)) buffer.WriteInt(EntityId);
                break;
            case EnumProtocolVersion.V1181:
            case EnumProtocolVersion.V1201:
                buffer.WriteVarInt(WindowId);
                buffer.WriteVarInt(WindowType);
                buffer.WriteString(WindowTitle);
                break;
            case EnumProtocolVersion.V1206:
            case EnumProtocolVersion.V1211:
                buffer.WriteVarInt(WindowId);
                buffer.WriteVarInt(WindowType);
                buffer.WriteNbtTag(NbtWindowTitle, version);
                break;
        }
    }

    public bool Handle(Connection connection)
        => false;
}
