using DotNetty.Buffers;
using Mass.Application.Event;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Minecraft.Events.Play;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Play;

[PacketVersion(EnumProtocolVersion.V1211, 4)]
[PacketVersion(EnumProtocolVersion.V1206, 4)]
[PacketVersion(EnumProtocolVersion.V12111, 6)]
[Packet(EnumConnectionState.Play, EnumPacketDirection.Serverbound)]
public class ServerboundChatCommandPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public ServerboundChatCommandPacket(EnumProtocolVersion version)
    {
    }

    public ServerboundChatCommandPacket(EnumProtocolVersion version, string command)
        : this(version)
    {
        Command = command;
    }

    public string Command { get; set; } = string.Empty;

    public void Read(IByteBuffer buffer) => Command = buffer.ReadString();

    public void Write(IByteBuffer buffer) => buffer.WriteString(Command);

    public bool Handle(Connection connection)
    {
        var eventClientChat = new EventClientChat(connection.Minecraft, "/" + Command);
        return EventBus.Instance.CallBack(eventClientChat);
    }
}
