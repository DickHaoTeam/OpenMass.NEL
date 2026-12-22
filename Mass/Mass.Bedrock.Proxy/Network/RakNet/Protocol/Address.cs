using System.Net;
using System.Net.Sockets;
using DotNetty.Buffers;

namespace Mass.Bedrock.Proxy.Network.RakNet.Protocol;

public static class Address
{
    public static IPEndPoint ReadAddress(this IByteBuffer buffer)
    {
        if (buffer.ReadByte() == 4)
        {
            var b = (byte)(255 - buffer.ReadByte());
            var b2 = (byte)(255 - buffer.ReadByte());
            var b3 = (byte)(255 - buffer.ReadByte());
            var b4 = (byte)(255 - buffer.ReadByte());
            var port = buffer.ReadUnsignedShort();
            return new IPEndPoint(new IPAddress([b, b2, b3, b4]), port);
        }
        buffer.ReadUnsignedShort();
        var port2 = buffer.ReadUnsignedShort();
        buffer.ReadAsBytes(4);
        return new IPEndPoint(new IPAddress(buffer.ReadAsBytes(16)), port2);
    }

    public static void WriteAddress(this IByteBuffer buffer, IPEndPoint address)
    {
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            buffer.WriteByte(4);
            var addressBytes = address.Address.GetAddressBytes();
            for (var i = 0; i < addressBytes.Length; i++)
            {
                buffer.WriteByte((byte)(255 - addressBytes[i]));
            }
            buffer.WriteUnsignedShort((ushort)address.Port);
        }
        else
        {
            buffer.WriteUnsignedShortLE(23);
            buffer.WriteUnsignedShort((ushort)address.Port);
            buffer.WriteInt(0);
            var addressBytes2 = address.Address.GetAddressBytes();
            buffer.WriteBytes(addressBytes2);
            buffer.WriteInt(0);
        }
    }
}
