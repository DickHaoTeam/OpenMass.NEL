using DotNetty.Buffers;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.Germ.Serverbound;

public class HytClientLink : GermPacket
{
    public HytClientLink()
    {
    }

    public HytClientLink(string version, string link)
    {
        Version = version;
        Link = link;
    }

    public string Version { get; set; } = string.Empty;

    public string Link { get; set; } = string.Empty;

    public override void Read(IByteBuffer buffer)
    {
        Version = buffer.ReadString();
        Link = buffer.ReadString();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Version);
        buffer.WriteString(Link);
    }
}
