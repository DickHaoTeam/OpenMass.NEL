using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Common;

public class CookieRequestPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public CookieRequestPacket(EnumProtocolVersion version)
    {
    }

    public string Key { get; set; } = string.Empty;

    public void Read(IByteBuffer buffer) => Key = buffer.ReadString();

    public void Write(IByteBuffer buffer) => buffer.WriteString(Key);

    public bool Handle(Connection connection)
        => false;
}
