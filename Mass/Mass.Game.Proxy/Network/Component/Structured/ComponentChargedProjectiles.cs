using System.Collections.Generic;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Network.Interface;
using Mass.Game.Proxy.Network.Item;

namespace Mass.Game.Proxy.Network.Component.Structured;

[Component(EnumProtocolVersion.V1206, 29)]
public class ComponentChargedProjectiles(EnumProtocolVersion version)
    : IComponent, IBufferCodec, IBufferSerializable, IBufferDeserializable
{
    public List<Slot?> Projectiles { get; set; } = [];

    public void Read(IByteBuffer buffer) => Projectiles = buffer.ReadPrefixedArray(_ => buffer.ReadSlot(version));

    public void Write(IByteBuffer buffer)
    {
        buffer.WritePrefixedArray(Projectiles, projectile => { buffer.WriteSlot(projectile, version); });
    }
}
