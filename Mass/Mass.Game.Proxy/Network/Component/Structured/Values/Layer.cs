using DotNetty.Buffers;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Component.Structured.Values;

public class Layer : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public Layer()
    {
    }

    public Layer(int bannerPatternHolderId, int dyeColorId)
        : this()
    {
        BannerPatternHolderId = bannerPatternHolderId;
        DyeColorId = dyeColorId;
    }

    public int BannerPatternHolderId { get; set; }

    public int DyeColorId { get; set; }

    public void Read(IByteBuffer buffer)
    {
        BannerPatternHolderId = buffer.ReadVarInt();
        DyeColorId = buffer.ReadVarInt();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(BannerPatternHolderId);
        buffer.WriteVarInt(DyeColorId);
    }
}
