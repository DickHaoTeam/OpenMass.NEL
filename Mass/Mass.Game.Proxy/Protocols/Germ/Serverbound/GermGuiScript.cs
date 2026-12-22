using DotNetty.Buffers;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.Germ.Serverbound;

public class GermGuiScript : GermPacket
{
    public GermGuiScript()
    {
    }

    public GermGuiScript(string gui, string part, string command)
    {
        Gui = gui;
        Part = part;
        Command = command;
    }

    public string Gui { get; set; } = string.Empty;

    public string Part { get; set; } = string.Empty;

    public string Command { get; set; } = string.Empty;

    public override void Read(IByteBuffer buffer)
    {
        Gui = buffer.ReadString();
        Part = buffer.ReadString();
        Command = buffer.ReadString();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Gui);
        buffer.WriteString(Part);
        buffer.WriteString(Command);
    }
}
