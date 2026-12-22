using DotNetty.Buffers;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.Germ.Serverbound;

public class OhMyGodClientLink : GermPacket
{
    public OhMyGodClientLink()
    {
    }

    public OhMyGodClientLink(string serverAddress, string pluginName, string pluginVersion, string link)
    {
        ServerAddress = serverAddress;
        PluginName = pluginName;
        PluginVersion = pluginVersion;
        Link = link;
    }

    public string ServerAddress { get; set; } = string.Empty;

    public string PluginName { get; set; } = string.Empty;

    public string PluginVersion { get; set; } = string.Empty;

    public string Link { get; set; } = string.Empty;

    public override void Read(IByteBuffer buffer)
    {
        ServerAddress = buffer.ReadString();
        PluginName = buffer.ReadString();
        PluginVersion = buffer.ReadString();
        Link = buffer.ReadString();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteString(ServerAddress);
        buffer.WriteString(PluginName);
        buffer.WriteString(PluginVersion);
        buffer.WriteString(Link);
    }
}
