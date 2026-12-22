using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Minecraft;
using Mass.Game.Proxy.Network;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Item;
using Mass.Game.Proxy.Network.Packet;

namespace Mass.Game.Proxy.Packets.Common;

public abstract class KnownPacksPacket : IPacket, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public List<KnownPack> KnownPacks { get; set; } = [];

    public void Read(IByteBuffer buffer) => KnownPacks = buffer.ReadPrefixedArray(_ => buffer.ReadKnownPack());

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(KnownPacks, pack => { buffer.WriteKnownPack(pack); });
    }

    public bool Handle(Connection connection)
        => false;
}
