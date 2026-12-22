using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Minecraft.Events.Handshake;

public class EventHandshakeExtraData(Minecraft minecraft, EnumProtocolVersion version) : EventMinecraft(minecraft)
{
    public EnumProtocolVersion Version { get; } = version;

    public string HostNameExtraData { get; set; } = string.Empty;
}
