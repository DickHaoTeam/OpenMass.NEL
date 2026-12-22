using DotNetty.Buffers;

namespace Mass.Bedrock.Proxy.Network;

public static class PackEntryCodec
{
    public static PackEntry ReadPackEntry(this IByteBuffer buffer)
    {
        var id = buffer.ReadString();
        var version = buffer.ReadString();
        var name = buffer.ReadString();
        return new PackEntry
        {
            Id = id,
            Version = version,
            Name = name
        };
    }

    public static void WritePackEntry(this IByteBuffer buffer, PackEntry entry)
    {
        buffer.WriteString(entry.Id);
        buffer.WriteString(entry.Version);
        buffer.WriteString(entry.Name);
    }
}
