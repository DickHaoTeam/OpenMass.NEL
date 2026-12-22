using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Item;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[Packet(EnumConnectionState.Play, EnumPacketDirection.Clientbound)]
[PacketVersion(EnumProtocolVersion.V1206, 19)]
public class ClientboundSetContainerContentPacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public byte WindowId { get; set; }

    public int StateId { get; set; }

    public List<Slot?> Slots { get; set; } = [];

    public Slot? Carried { get; set; }

    public void Read(IByteBuffer buffer)
    {
        WindowId = buffer.ReadByte();
        StateId = buffer.ReadVarInt();
        Slots = buffer.ReadPrefixedArray(_ => buffer.ReadSlot(version));
        Carried = buffer.ReadSlot(version);
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteByte(WindowId);
        buffer.WriteVarInt(StateId);
        buffer.WritePrefixedArray(Slots, slot => { buffer.WriteSlot(slot, version); });
        buffer.WriteSlot(Carried, version);
    }

    public bool Handle(Connection connection)
        => false;
}
