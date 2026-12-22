using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Configuration;

[PacketVersion(EnumProtocolVersion.V1218, 15)]
[PacketVersion(EnumProtocolVersion.V1219, 15)]
[PacketVersion(EnumProtocolVersion.V12111, 15)]
[Packet(EnumConnectionState.Configuration, EnumPacketDirection.Clientbound)]
public class ClientboundCustomReportDetailsPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ClientboundCustomReportDetailsPacket(EnumProtocolVersion version)
    {
    }

    public Dictionary<string, string> ReportDetails { get; set; } = [];

    public void Read(IByteBuffer buffer) =>
        ReportDetails = buffer.ReadMap(_ => buffer.ReadString(), _ => buffer.ReadString());

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteMap(ReportDetails, title => { buffer.WriteString(title); },
            description => { buffer.WriteString(description); });
    }

    public bool Handle(Connection connection)
        => false;
}
