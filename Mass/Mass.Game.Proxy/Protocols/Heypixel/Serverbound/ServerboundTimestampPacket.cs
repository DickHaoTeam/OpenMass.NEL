using System;
using MsgPack;

namespace Mass.Game.Proxy.Protocols.Heypixel.Serverbound;

public class ServerboundTimestampPacket(HeypixelProtocol protocol) : HeypixelPacket(protocol)
{
    public override void Write(Packer packer) =>
        packer.WriteUInt64((ulong)DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
}
