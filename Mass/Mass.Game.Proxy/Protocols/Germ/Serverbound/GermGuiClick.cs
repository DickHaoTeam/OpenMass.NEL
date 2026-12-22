using DotNetty.Buffers;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.Germ.Serverbound;

public class GermGuiClick : GermPacket
{
    public GermGuiClick()
    {
    }

    public GermGuiClick(string gui, string path, int action)
    {
        Gui = gui;
        Path = path;
        Action = action;
    }

    public string Gui { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;

    public int Action { get; set; }

    public override void Read(IByteBuffer buffer)
    {
        Gui = buffer.ReadString();
        Path = buffer.ReadString();
        Action = buffer.ReadInt();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Gui);
        buffer.WriteString(Path);
        buffer.WriteInt(Action);
    }
}
