using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Minecraft;
using Mass.Bedrock.Proxy.Network;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft;

[Packet(EnumPacketDirection.Clientbound, 6u)]
public class ClientboundResourcePacksInfoPacket : PacketBase
{
    public bool MustAccept { get; set; }

    public bool HasAddons { get; set; }

    public bool HasScripts { get; set; }

    public bool DisableVibrantVisuals { get; set; }

    public WorldTemplate WorldTemplate { get; set; } = new();

    public List<TexturePack> TexturePacks { get; set; } = [];

    public override void Read(IByteBuffer buffer)
    {
        MustAccept = buffer.ReadBoolean();
        HasAddons = buffer.ReadBoolean();
        HasScripts = buffer.ReadBoolean();
        DisableVibrantVisuals = buffer.ReadBoolean();
        WorldTemplate = buffer.ReadWorldTemplate();
        var num = buffer.ReadUnsignedShortLE();
        for (var i = 0; i < num; i++)
        {
            TexturePacks.Add(buffer.ReadTexturePack());
        }
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteBoolean(MustAccept);
        buffer.WriteBoolean(HasAddons);
        buffer.WriteBoolean(HasScripts);
        buffer.WriteBoolean(DisableVibrantVisuals);
        buffer.WriteWorldTemplate(WorldTemplate);
        buffer.WriteShortLE(TexturePacks.Count);
        foreach (TexturePack texturePack in TexturePacks)
        {
            buffer.WriteTexturePack(texturePack);
        }
    }

    public override bool Handle(Connection connection)
 => false;
}
