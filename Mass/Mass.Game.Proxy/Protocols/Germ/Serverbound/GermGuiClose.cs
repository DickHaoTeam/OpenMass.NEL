using DotNetty.Buffers;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.Germ.Serverbound;

public class GermGuiClose : GermPacket
{
    public GermGuiClose()
    {
    }

    public GermGuiClose(string gui)
    {
        Gui = gui;
    }

    public string Gui { get; set; } = string.Empty;

    public override void Read(IByteBuffer buffer) => Gui = buffer.ReadString();

    public override void Write(IByteBuffer buffer) => buffer.WriteString(Gui);
}
