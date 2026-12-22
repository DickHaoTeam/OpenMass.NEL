using System;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;

namespace Mass.Game.Proxy.Network.Particle;

[Particle(EnumProtocolVersion.V1206, 45)]
public class ParticleVibration : ParticleBase
{
    public ParticleVibration(EnumProtocolVersion version, int id) : base(id)
    {
    }

    public int PositionSourceType { get; set; }

    public Position? BlockPosition { get; set; }

    public int EntityId { get; set; }

    public float EntityEyeHeight { get; set; }

    public int ArrivalInTicks { get; set; }

    public override void Read(IByteBuffer buffer)
    {
        PositionSourceType = buffer.ReadVarInt();
        var positionSourceType = PositionSourceType;
        if (positionSourceType != 0)
        {
            if (positionSourceType != 1)
                throw new NotSupportedException($"Position source type {PositionSourceType} is not supported");
            EntityId = buffer.ReadVarInt();
            EntityEyeHeight = buffer.ReadFloat();
        }
        else
        {
            BlockPosition = buffer.ReadPosition();
        }

        ArrivalInTicks = buffer.ReadVarInt();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteVarInt(PositionSourceType);
        if (PositionSourceType != 0)
        {
            if (PositionSourceType != 1)
                throw new NotSupportedException($"Position source type {PositionSourceType} is not supported");
            buffer.WriteVarInt(EntityId);
            buffer.WriteFloat(EntityEyeHeight);
        }
        else
        {
            buffer.WritePosition(BlockPosition.GetValueOrDefault());
        }

        buffer.WriteVarInt(ArrivalInTicks);
    }
}
