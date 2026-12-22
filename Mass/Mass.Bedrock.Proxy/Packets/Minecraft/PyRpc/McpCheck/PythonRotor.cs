using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Mass.Bedrock.Proxy.Packets.Minecraft.PyRpc.McpCheck;

public sealed class PythonRotor
{
    private readonly int[] _key;

    private readonly int[] _position = [1, 1, 1, 1, 1, 1];

    private readonly int[] _advance = [1, 1, 1, 1, 1, 1];

    private readonly int[][] _rotors = [.. from _ in Enumerable.Range(0, 6)
                                           select new int[256]];

    private int[] _seed;

    private PythonRotor(byte[] keyBytes)
    {
        int[] array = [995, 576, 767];
        for (var num = 0; num < keyBytes.Length; num++)
        {
            var b = keyBytes[num];
            array[0] = (int)((Rotate((uint)array[0]) + b) & 0xFFFF);
            array[1] = (int)((Rotate((uint)array[1]) ^ b) & 0xFFFF);
            array[2] = (int)((Rotate((uint)array[2]) - b) & 0xFFFF);
        }
        _key =
        [
            (int)Signed((uint)array[0]),
            (int)Signed((uint)(array[1] | 1)),
            (int)Signed((uint)array[2])
        ];
        _seed = [.. _key];
        Initialize();
    }

    public static byte[] Decrypt(byte[] data)
    {
        return new PythonRotor(Encoding.ASCII.GetBytes("j2h56ogodh3skj2h56ogodh3skj2h56ogodh3skj2h56ogodh3sk=dziaq;j2h56ogodh3sk|`o=5v7!\"-276=dziaq;j2h56ogodh3sk|`o=5v7!\"-276=dziaq;j2h56ogodh3sk|`o=5v7!\"-276=dziaq;j2h56ogodh3sk|`o=5v7!\"-276=dziaq;j2h56ogodh3sk|`o=5v7!\"-276$@=dziaq;=dziaq;=dziaq;=dziaq;=dziaq;=dziaq;=dziaq;|`o=5v7!\"-276|`o=5v7!\"-276&]`")).Run(data);
    }

    private byte[] Run(byte[] data)
    {
        byte[] array = [.. data];
        for (var i = 0; i < array.Length; i++)
        {
            int num = array[i];
            for (var num2 = 5; num2 >= 0; num2--)
            {
                num = _position[num2] ^ _rotors[num2][num];
            }
            array[i] = (byte)num;
            for (var j = 0; j < 6; j++)
            {
                var num3 = _position[j] + _advance[j];
                _position[j] = num3 & 0xFF;
                if (num3 >= 256 && j + 1 < 6)
                {
                    _position[j + 1] = (_position[j + 1] + 1) & 0xFF;
                }
            }
        }
        return array;
    }

    private void Initialize()
    {
        _seed = [.. _key];
        for (var i = 0; i < 6; i++)
        {
            _position[i] = (int)RandomBelow(256u);
            _advance[i] = (int)(1 + 2 * RandomBelow(128u));
            int[] array = [.. Enumerable.Range(0, 256)];
            var num = 256;
            while (num >= 2)
            {
                var num2 = (int)RandomBelow((uint)num--);
                var num3 = array[num2];
                array[num2] = array[num];
                array[num] = num3;
                _rotors[i][num3] = num;
            }
            _rotors[i][array[0]] = 0;
        }
    }

    private uint RandomBelow(uint upper)
 => (uint)((int)(Random() * (int)upper) % (int)upper);

    private double Random()
    {
        var num = 171 * Rem(_seed[0], 177) - 2 * Div(_seed[0], 177);
        var num2 = 172 * Rem(_seed[1], 176) - 35 * Div(_seed[1], 176);
        var num3 = 170 * Rem(_seed[2], 178) - 63 * Div(_seed[2], 178);
        if (num < 0)
        {
            num += 30269;
        }
        if (num2 < 0)
        {
            num2 += 30307;
        }
        if (num3 < 0)
        {
            num3 += 30323;
        }
        _seed = [num, num2, num3];
        var num4 = num / 30269.0 + num2 / 30307.0 + num3 / 30323.0;
        return num4 - Math.Truncate(num4);
    }

    private static uint Rotate(uint value)
 => ((value << 3) | (uint)((int)value >> 13)) & 0xFFFF;

    private static uint Signed(uint value)
 => (uint)(short)(value & 0xFFFF);

    private static int Div(int a, int b)
 => a / b;

    private static int Rem(int a, int b)
 => a % b;
}
