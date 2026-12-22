using DotNetty.Buffers;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.Germ.Serverbound;

public class GermGuiClickDown : GermPacket
{
    public GermGuiClickDown()
    {
    }

    public GermGuiClickDown(string type, string top, string name, int action, int x, int y)
    {
        Type = type;
        Top = top;
        Name = name;
        Action = action;
        X = x;
        Y = y;
    }

    public string Type { get; set; } = string.Empty;

    public string Top { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int Action { get; set; }

    public int X { get; set; }

    public int Y { get; set; }

    public override void Read(IByteBuffer buffer)
    {
        Type = buffer.ReadString();
        Top = buffer.ReadString();
        Name = buffer.ReadString();
        Action = buffer.ReadInt();
        X = buffer.ReadInt();
        Y = buffer.ReadInt();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteString(Type);
        buffer.WriteString(Top);
        buffer.WriteString(Name);
        buffer.WriteInt(Action);
        buffer.WriteInt(X);
        buffer.WriteInt(Y);
    }
}
