using System.IO;
using System.IO.Compression;
using System.Linq;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Network.Minecraft.Codec;

public class CompressionEncoder : IPacketCodec
{
    public byte[] ProcessBytes(byte[] bytes)
    {
        var memoryStream = new MemoryStream(bytes);
        MemoryStream memoryStream2 = new();
        DeflateStream destination;
        DeflateStream deflateStream = (destination = new DeflateStream(memoryStream2, CompressionMode.Compress));
        memoryStream.CopyTo(destination);
        deflateStream.Close();
        return new byte[1].Concat(memoryStream2.ToArray()).ToArray();
    }
}
