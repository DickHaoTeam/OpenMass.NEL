using System.IO;
using System.IO.Compression;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Codec;

public class CompressionDecoder : IPacketCodec
{
    public byte[] ProcessBytes(byte[] bytes)
    {
        if (bytes[0] == byte.MaxValue)
        {
            return bytes[1..];
        }
        var stream = new MemoryStream(bytes[1..]);
        MemoryStream memoryStream = new();
        new DeflateStream(stream, CompressionMode.Decompress).CopyTo(memoryStream);
        return memoryStream.ToArray();
    }
}
