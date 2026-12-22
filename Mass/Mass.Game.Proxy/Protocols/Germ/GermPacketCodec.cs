using System;
using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Protocols.Germ.Clientbound;
using Mass.Game.Proxy.Protocols.Germ.Serverbound;

namespace Mass.Game.Proxy.Protocols.Germ;

public static class GermPacketCodec
{
    private static readonly Dictionary<int, Type> ClientboundPackets;

    private static readonly Dictionary<Type, int> ServerboundPackets;

    static GermPacketCodec()
    {
        ClientboundPackets = [];
        ServerboundPackets = [];
        RegisterClientboundPacket(3, typeof(GermGuiContent));
        RegisterClientboundPacket(-1, typeof(GermWrappedPacket));
        RegisterClientboundPacket(72, typeof(HytClientLinkRequest));
        RegisterClientboundPacket(73, typeof(HytGermGuiContent));
        RegisterClientboundPacket(714, typeof(HytPacket714));
        RegisterClientboundPacket(731, typeof(HytPacket731));
        RegisterClientboundPacket(76, typeof(HytPartyOpen));
        RegisterClientboundPacket(37, typeof(OhMyGodClientLinkRequest));
        RegisterClientboundPacket(6, typeof(OhMyGodMenuOpen));
        RegisterServerboundPacket(13, typeof(GermGuiClick));
        RegisterServerboundPacket(12, typeof(GermGuiClickDown));
        RegisterServerboundPacket(11, typeof(GermGuiClose));
        RegisterServerboundPacket(4, typeof(GermGuiOpen));
        RegisterServerboundPacket(2, typeof(GermGuiScript));
        RegisterServerboundPacket(3, typeof(GermKeyInput));
        RegisterServerboundPacket(16, typeof(HytClientLink));
        RegisterServerboundPacket(26, typeof(HytGermGuiScript));
        RegisterServerboundPacket(16, typeof(OhMyGodClientLink));
    }

    private static void RegisterClientboundPacket(int id, Type type) => ClientboundPackets[id] = type;

    private static void RegisterServerboundPacket(int id, Type type) => ServerboundPackets[type] = id;

    public static GermPacket? ReadGermPacket(this IByteBuffer buffer)
    {
        var key = buffer.ReadInt();
        if (ClientboundPackets.TryGetValue(key, out var value))
        {
            try
            {
                if (Activator.CreateInstance(value) is not GermPacket obj) return null;
                obj.Read(buffer);
                return obj;
            }
            catch
            {
            }

            return null;
        }

        return null;
    }

    public static IByteBuffer WriteGermPacket(this IByteBuffer buffer, GermPacket packet)
    {
        if (!ServerboundPackets.TryGetValue(packet.GetType(), out var value)) throw new ArgumentException();
        buffer.WriteInt(value);
        packet.Write(buffer);
        return buffer;
    }
}
