using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DotNetty.Buffers;
using Mass.Bedrock.Proxy.Minecraft;
using Mass.Bedrock.Proxy.Network.Minecraft.Enums;

namespace Mass.Bedrock.Proxy.Network.Packet;

public static class PacketBatchCodec
{
    public static PacketBatchResult Process(EnumPacketDirection direction, byte[] data, Connection connection)
    {
        IByteBuffer byteBuffer = Unpooled.WrappedBuffer(data);
        IByteBuffer byteBuffer2 = Unpooled.Buffer();
        List<PacketBase> list = [];
        var hasPackets = false;
        while (byteBuffer.IsReadable())
        {
            var num = byteBuffer.ReadUnsignedVarInt32();
            if (num == 0 || num > (uint)byteBuffer.ReadableBytes)
            {
                throw new InvalidDataException($"Invalid packet length {num}, remaining {byteBuffer.ReadableBytes}.");
            }
            var array = byteBuffer.ReadAsBytes((int)num);
            IByteBuffer byteBuffer3 = Unpooled.WrappedBuffer(array);
            var num2 = byteBuffer3.ReadUnsignedVarInt32();
            var id = num2 & 0x3FF;
            var packet = PacketManager.Instance.GetPacket(direction, id);
            var array2 = array;
            var flag = false;
            var flag2 = false;
            if (packet != null)
            {
                try
                {
                    packet.Read(byteBuffer3);
                    flag = packet.Handle(connection);
                    flag2 = !flag;
                    if (!flag)
                    {
                        array2 = PacketBase.WriteInner(num2, packet);
                        if (byteBuffer3.IsReadable())
                        {
                            var second = byteBuffer3.ReadAsBytes();
                            array2 = [.. array2, .. second];
                        }
                    }
                }
                catch (Exception exception)
                {
                    array2 = array;
                    flag = false;
                    flag2 = false;
                    BedrockProxy.Logger.Error(exception, "Error handling packet.");
                }
            }
            if (!flag)
            {
                byteBuffer2.WriteUnsignedVarInt32((uint)array2.Length);
                byteBuffer2.WriteBytes(array2);
                hasPackets = true;
                if (flag2 && packet != null)
                {
                    list.Add(packet);
                }
            }
        }
        var packetBatchResult = new PacketBatchResult
        {
            Data = byteBuffer2.ReadAsBytes(),
            HasPackets = hasPackets
        };
        packetBatchResult.AfterPackets.AddRange(list);
        return packetBatchResult;
    }
}
