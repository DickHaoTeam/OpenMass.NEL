using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Protocols.Germ.Serverbound;

public class GermKeyInput : GermPacket
{
    public GermKeyInput()
    {
    }

    public GermKeyInput(LwjglInputKeyboard key, bool pressed)
    {
        Key = (int)key;
        Pressed = pressed;
    }

    public int Key { get; set; }

    public bool Pressed { get; set; }

    public override void Read(IByteBuffer buffer)
    {
        Key = buffer.ReadInt();
        Pressed = buffer.ReadBoolean();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteInt(Key);
        buffer.WriteBoolean(Pressed);
    }
}
