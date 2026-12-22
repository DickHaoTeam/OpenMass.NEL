using DotNetty.Buffers;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.Germ.Serverbound;

public class HytGermGuiScript : GermPacket
{
    public HytGermGuiScript()
    {
    }

    public HytGermGuiScript(string gui, string command)
    {
        Gui = gui;
        Command = command;
    }

    public string Gui { get; set; } = string.Empty;

    public string Command { get; set; } = string.Empty;

    public override void Read(IByteBuffer buffer)
    {
        Gui = buffer.ReadString();
        Command = buffer.ReadString();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Gui);
        buffer.WriteString(Command);
    }
}
