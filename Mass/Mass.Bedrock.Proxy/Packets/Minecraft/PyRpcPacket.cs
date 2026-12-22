using System;
using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Minecraft;
using Mass.Bedrock.Proxy.Network;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;
using Mass.Bedrock.Proxy.Network.Packet;

namespace Mass.Bedrock.Proxy.Packets.Minecraft;

public abstract class PyRpcPacket : PacketBase
{
    public uint OpType;

    public abstract EnumPacketDirection Direction { get; }

    public byte[] Data { get; set; } = [];

    public override void Read(IByteBuffer buffer)
    {
        var length = buffer.ReadUnsignedVarInt32();
        Data = buffer.ReadAsBytes((int)length);
        OpType = buffer.ReadUnsignedInt();
    }

    public override void Write(IByteBuffer buffer)
    {
        buffer.WriteUnsignedVarInt32((uint)Data.Length);
        buffer.WriteBytes(Data);
        buffer.WriteInt((int)OpType);
    }

    public override bool Handle(Connection connection)
    {
        PyRpcPacketBase? pyRpcPacketBase;
        try
        {
            pyRpcPacketBase = Mass.Bedrock.Proxy.Network.PyRpc.AsPyRpc(Direction, Data);
        }
        catch (Exception exception)
        {
            BedrockProxy.Logger.Debug(exception, "[{Direction}] Invalid PyRpc envelope.", Direction);
            return false;
        }
        if (pyRpcPacketBase == null)
        {
            return false;
        }
        if (!pyRpcPacketBase.Handle(connection))
        {
            Data = Mass.Bedrock.Proxy.Network.PyRpc.Serialize(pyRpcPacketBase);
            return false;
        }
        return true;
    }
}
