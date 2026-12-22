using DotNetty.Buffers;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Item;

public class GlobalPos : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public GlobalPos()
    {
    }

    public GlobalPos(string dimension, Position blockPos)
        : this()
    {
        Dimension = dimension;
        BlockPos = blockPos;
    }

    public string Dimension { get; set; } = string.Empty;

    public Position BlockPos { get; set; }

    public void Read(IByteBuffer buffer)
    {
        Dimension = buffer.ReadString();
        BlockPos = buffer.ReadPosition();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Dimension);
        buffer.WritePosition(BlockPos);
    }
}
