using DotNetty.Buffers;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Common;

public abstract class PingPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public long Payload { get; set; }

    public void Read(IByteBuffer buffer) => Payload = buffer.ReadLong();

    public void Write(IByteBuffer buffer) => buffer.WriteLong(Payload);

    public abstract bool Handle(Connection connection);
}
