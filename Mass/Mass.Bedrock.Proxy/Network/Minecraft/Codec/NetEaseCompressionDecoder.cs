using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Codec;

public sealed class NetEaseCompressionDecoder(NetEaseCompressionState state) : IPacketCodec
{
    public byte[] ProcessBytes(byte[] bytes)
 => state.Decompress(bytes);
}
