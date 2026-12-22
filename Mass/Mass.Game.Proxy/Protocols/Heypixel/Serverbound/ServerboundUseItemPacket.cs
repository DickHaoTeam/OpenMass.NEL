using MsgPack;

namespace Mass.Game.Proxy.Protocols.Heypixel.Serverbound;

public class ServerboundUseItemPacket(HeypixelProtocol protocol) : HeypixelPacket(protocol)
{
    public double BlockX;

    public double BlockY;

    public double BlockZ;

    public int Face;

    public bool InsideBlock;

    public bool IsHand;

    public double LocationX;

    public double LocationY;

    public double LocationZ;

    public float PlayerPitch;

    public float PlayerYaw;

    public int Sequence = 1;
    public double X;

    public double Y;

    public double Z;

    public override void Write(Packer packer)
    {
        packer.WriteDouble(X);
        packer.WriteDouble(Y);
        packer.WriteDouble(Z);
        packer.WriteInt32(Face);
        packer.WriteInt32(Sequence);
        packer.WriteDouble(LocationX);
        packer.WriteDouble(LocationY);
        packer.WriteDouble(LocationZ);
        packer.WriteDouble(BlockX);
        packer.WriteDouble(BlockY);
        packer.WriteDouble(BlockZ);
        packer.WriteBool(InsideBlock);
        packer.WriteFloat(PlayerYaw);
        packer.WriteFloat(PlayerPitch);
        packer.WriteBool(IsHand);
    }
}
