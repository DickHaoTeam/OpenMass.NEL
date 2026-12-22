using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Minecraft;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;

namespace Mass.Bedrock.Proxy.Network.Packet;

public abstract class PacketBase
{
    public abstract void Read(IByteBuffer buffer);

    public abstract void Write(IByteBuffer buffer);

    public virtual bool Handle(Connection connection)
 => false;

    public virtual void After(Connection connection)
    {
    }

    public static PacketBase? Read(EnumPacketDirection direction, byte[] data)
    {
        IByteBuffer buffer = Unpooled.WrappedBuffer(data);
        var id = buffer.ReadUnsignedVarInt32() & 0x3FF;
        var packet = PacketManager.Instance.GetPacket(direction, id);
        if (packet == null)
        {
            return null;
        }
        packet.Read(buffer);
        return packet;
    }

    public static byte[] Write(PacketBase packet)
    {
        var array = WriteInner(PacketManager.Instance.GetPacketId(packet.GetType()), packet);
        IByteBuffer byteBuffer = Unpooled.Buffer();
        byteBuffer.WriteUnsignedVarInt32((uint)array.Length);
        byteBuffer.WriteBytes(array);
        return byteBuffer.ReadAsBytes();
    }

    internal static byte[] WriteInner(uint header, object packet)
    {
        IByteBuffer buffer = Unpooled.Buffer();
        buffer.WriteUnsignedVarInt32(header);
        ((PacketBase)packet).Write(buffer);
        return buffer.ReadAsBytes();
    }
}
