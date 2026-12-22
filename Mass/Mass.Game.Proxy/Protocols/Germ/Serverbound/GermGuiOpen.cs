using DotNetty.Buffers;
using Mass.Game.Proxy.Network;

namespace Mass.Game.Proxy.Protocols.Germ.Serverbound;

public class GermGuiOpen : GermPacket
{
    public GermGuiOpen()
    {
    }

    public GermGuiOpen(int num1, int num2, string name1, string name2, string name3)
    {
        Num1 = num1;
        Num2 = num2;
        Name1 = name1;
        Name2 = name2;
        Name3 = name3;
    }

    public int Num1 { get; set; }

    public int Num2 { get; set; }

    public string Name1 { get; set; } = string.Empty;

    public string Name2 { get; set; } = string.Empty;

    public string Name3 { get; set; } = string.Empty;

    public override void Read(IByteBuffer buffer)
    {
        Num1 = buffer.ReadInt();
        Num2 = buffer.ReadInt();
        Name1 = buffer.ReadString();
        Name2 = buffer.ReadString();
        Name3 = buffer.ReadString();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteInt(Num1);
        buffer.WriteInt(Num2);
        buffer.WriteString(Name1);
        buffer.WriteString(Name2);
        buffer.WriteString(Name3);
    }
}
