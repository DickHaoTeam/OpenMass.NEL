using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Mass.Bedrock.Proxy.Packets.Minecraft.PyRpc.McpCheck;

public static class Redirect
{
    private static readonly byte[] Rc4Key =
    [
        141, 6, 232, 200, 183, 215, 183, 40, 70, 81,
        174, 4
    ];

    public static byte[] ReadModule(byte[] data)
    {
        data = PythonRotor.Decrypt(data);
        data = ZlibDecompress(data);
        data = ReverseData(data);
        return data;
    }

    public static (string first, string second) FindSalt(byte[] data)
    {
        var num = 141;
        var num2 = BitConverter.ToInt32(data, num);
        num += 4;
        var item = Encoding.ASCII.GetString(Rc4.Process(Rc4Key, data[num..(num + num2)]));
        num += num2 + 1;
        var num3 = BitConverter.ToInt32(data, num);
        num += 4;
        var item2 = Encoding.ASCII.GetString(Rc4.Process(Rc4Key, data[num..(num + num3)]));
        return (first: item, second: item2);
    }

    private static byte[] ZlibDecompress(byte[] data)
    {
        using var stream = new MemoryStream(data);
        using var zLibStream = new ZLibStream(stream, CompressionMode.Decompress);
        using MemoryStream memoryStream = new();
        zLibStream.CopyTo(memoryStream);
        return memoryStream.ToArray();
    }

    private static byte[] ReverseData(byte[] data)
    {
        data = [.. data];
        for (var i = 0; i < 130; i++)
        {
            data[i] ^= 156;
        }
        Array.Reverse(data);
        return data;
    }
}
