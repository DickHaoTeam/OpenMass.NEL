using MsgPack;

namespace Mass.Game.Proxy.Protocols.Heypixel.Serverbound;

public class ServerboundCpsPacket(HeypixelProtocol protocol) : HeypixelPacket(protocol)
{
    public int LeftCps { get; set; }

    public int RightCps { get; set; }

    public override void Write(Packer packer)
    {
        packer.WriteInt32(LeftCps);
        packer.WriteInt32(RightCps);
    }
}
