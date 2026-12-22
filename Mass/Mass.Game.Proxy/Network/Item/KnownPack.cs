using DotNetty.Buffers;
using Mass.Game.Proxy.Network.Interface;

namespace Mass.Game.Proxy.Network.Item;

public class KnownPack : IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public KnownPack()
    {
    }

    public KnownPack(string @namespace, string id, string version)
        : this()
    {
        Namespace = @namespace;
        Id = id;
        Version = version;
    }

    public string Namespace { get; set; } = string.Empty;

    public string Id { get; set; } = string.Empty;

    public string Version { get; set; } = string.Empty;

    public void Read(IByteBuffer buffer)
    {
        Namespace = buffer.ReadString();
        Id = buffer.ReadString();
        Version = buffer.ReadString();
    }

    public void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Namespace);
        buffer.WriteString(Id);
        buffer.WriteString(Version);
    }
}
