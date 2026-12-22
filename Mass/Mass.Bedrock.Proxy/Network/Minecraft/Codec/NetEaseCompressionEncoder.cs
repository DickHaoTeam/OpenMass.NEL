using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Codec;

public sealed class NetEaseCompressionEncoder(NetEaseCompressionState state) : IPacketCodec
{
    public byte[] ProcessBytes(byte[] bytes)
 => state.Compress(bytes);
}
