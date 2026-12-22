using DotNetty.Buffers;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.Germ.Clientbound;

public class GermGuiContent : GermPacket
{
    public string Type { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Yml { get; set; } = string.Empty;

    public override void Read(IByteBuffer buffer)
    {
        Type = buffer.ReadString();
        Name = buffer.ReadString();
        Yml = buffer.ReadString();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Type);
        buffer.WriteString(Name);
        buffer.WriteString(Yml);
    }
}
