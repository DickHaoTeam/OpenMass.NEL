using System.Collections.Generic;
using DotNetty.Buffers;

namespace Mass.Bedrock.Proxy.Network.RakNet.Protocol;

public static class Sequence
{
    public static List<AckRange> ReadSequences(this IByteBuffer buffer, ushort recordCount)
    {
        List<AckRange> list = [];
        for (ushort num = 0; num < recordCount; num++)
        {
            var b = buffer.ReadByte();
            var num2 = buffer.ReadTriadLE();
            if (b != 1)
            {
                var end = buffer.ReadTriadLE();
                list.Add(new AckRange(num2, end));
            }
            else
            {
                list.Add(new AckRange(num2, num2));
            }
        }
        return list;
    }

    public static void WriteSequences(this IByteBuffer buffer, List<AckRange> sequences)
    {
        foreach (AckRange sequence in sequences)
        {
            var b = ((sequence.Start == sequence.End) ? ((byte)1) : ((byte)0));
            buffer.WriteByte(b);
            buffer.WriteTriadLE(sequence.Start);
            if (b == 0)
            {
                buffer.WriteTriadLE(sequence.End);
            }
        }
    }
}
