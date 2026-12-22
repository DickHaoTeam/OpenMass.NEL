using DotNetty.Buffers;

namespace Mass.Bedrock.Proxy.Network.Packet;

public interface IRakNetPacket
{
    void Read(IByteBuffer buffer);

    void Write(IByteBuffer buffer);

    static IRakNetPacket Read(byte[] data)
    {
        IByteBuffer byteBuffer = Unpooled.WrappedBuffer(data);
        var id = byteBuffer.ReadByte();
        IRakNetPacket rakNetPacket = PacketManager.Instance.GetRakNetPacket(id);
        rakNetPacket.Read(byteBuffer);
        return rakNetPacket;
    }

    static byte[] Write(IRakNetPacket packet)
    {
        IByteBuffer byteBuffer = Unpooled.Buffer();
        byteBuffer.WriteByte((byte)PacketManager.Instance.GetRakNetPacketId(packet.GetType()));
        packet.Write(byteBuffer);
        return byteBuffer.ReadAsBytes();
    }
}
