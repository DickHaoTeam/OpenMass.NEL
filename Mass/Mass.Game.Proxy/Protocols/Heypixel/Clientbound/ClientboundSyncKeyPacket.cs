using MsgPack;

namespace Mass.Game.Proxy.Protocols.Heypixel.Clientbound;

public class ClientboundSyncKeyPacket(HeypixelProtocol protocol) : HeypixelPacket(protocol)
{
    public string Key { get; set; } = string.Empty;

    public override void Read(Unpacker unpacker) => Key = unpacker.ReadString();

    public override void Handle() => _ = Protocol.StartAntiCheatAsync(Key);
}
