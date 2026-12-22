using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Common;

public class CookieResponsePacket(EnumProtocolVersion version)
    : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public string Key { get; set; } = string.Empty;

    public Optional<byte[]> Data { get; set; } = Optional<byte[]>.Empty();

    public void Read(IByteBuffer buffer)
    {
        Key = buffer.ReadString();
        Data = buffer.ReadOptional(_ => buffer.ReadAsBytes(version));
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Key);
        buffer.WriteOptional(Data, data => { buffer.WriteAsBytes(data, version); });
    }

    public bool Handle(Connection connection)
        => false;
}
