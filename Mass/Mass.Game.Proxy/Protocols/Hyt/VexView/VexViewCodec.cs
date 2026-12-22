using System.Text;
using System.Text.Json;
using DotNetty.Buffers;
using Mass.Common.Extensions;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.Hyt.VexView;

public static class VexViewCodec
{
    public static IByteBuffer WriteVexViewPacket(this IByteBuffer buffer, VexViewPacket packet)
        => buffer.WriteBytes(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(packet)).ZipCompress());

    public static VexViewPacket? ReadVexViewPacket(this IByteBuffer buffer) =>
        JsonSerializer.Deserialize<VexViewPacket>(
            Encoding.UTF8.GetString(buffer.ReadAsBytes(buffer.ReadableBytes).ZipDecompress()));
}
