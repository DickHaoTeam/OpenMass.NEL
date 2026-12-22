using DotNetty.Buffers;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.Germ.Clientbound;

public class OhMyGodMenuOpen : GermPacket
{
    public string Name { get; set; } = string.Empty;

    public override void Read(IByteBuffer buffer) => Name = buffer.ReadString();

    public override void Write(IByteBuffer buffer) => buffer.WriteString(Name);
}
