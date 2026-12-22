using System;
using DotNetty.Buffers;
using Mass.Game.Proxy.Enums;
using Mass.Game.Proxy.Protocols.FakeForge.FmlHandshake.Messages;

namespace Mass.Game.Proxy.Protocols.FakeForge.FmlHandshake;

public static class FmlHandshakeMessageCodec
{
    public static FmlHandshakeMessage ReadFmlHandshakeMessage(this IByteBuffer buffer, EnumProtocolVersion version)
    {
        var b = buffer.ReadByte();
        FmlHandshakeMessage fmlHandshakeMessage = b switch
        {
            0 => new ServerHello(),
            2 => new ModList(),
            3 => version > EnumProtocolVersion.V1710 ? new RegistryData() : new ModIdData(),
            byte.MaxValue => new HandshakeAck(),
            254 => new HandshakeReset(),
            _ => throw new ArgumentOutOfRangeException("id", b, $"Invalid FmlHandshakeMessage {b}")
        };
        fmlHandshakeMessage.Read(buffer);
        return fmlHandshakeMessage;
    }

    public static IByteBuffer WriteFmlHandshakeMessage(this IByteBuffer buffer, FmlHandshakeMessage message,
        EnumProtocolVersion version)
    {
        byte b;
        if (message is not ClientHello)
        {
            if (message is ModList)
            {
                b = 2;
            }
            else if (message is not RegistryData)
            {
                if (message is not HandshakeAck)
                {
                    if (message is not ModIdData)
                        throw new ArgumentOutOfRangeException("message", message,
                            "Invalid FmlHandshakeMessage " + message.GetType().Name);
                    b = 3;
                }
                else
                {
                    b = byte.MaxValue;
                }
            }
            else
            {
                b = 3;
            }
        }
        else
        {
            b = 1;
        }

        var value = b;
        buffer.WriteByte(value);
        message.Write(buffer);
        return buffer;
    }
}
