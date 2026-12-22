using System.Linq;

namespace Mass.Bedrock.Proxy.Packets.Minecraft.PyRpc.McpCheck;

public static class Rc4
{
    public static byte[] Process(byte[] key, byte[] data)
    {
        int[] array = [.. Enumerable.Range(0, 256)];
        var num = 0;
        for (var i = 0; i < 256; i++)
        {
            num = (num + array[i] + key[i % key.Length]) & 0xFF;
            ref var reference = ref array[i];
            ref var reference2 = ref array[num];
            var num2 = array[num];
            var num3 = array[i];
            reference = num2;
            reference2 = num3;
        }
        var array2 = new byte[data.Length];
        var num4 = 0;
        num = 0;
        for (var j = 0; j < data.Length; j++)
        {
            num4 = (num4 + 1) & 0xFF;
            num = (num + array[num4]) & 0xFF;
            ref var reference = ref array[num4];
            ref var reference3 = ref array[num];
            var num3 = array[num];
            var num2 = array[num4];
            reference = num3;
            reference3 = num2;
            array2[j] = (byte)(data[j] ^ array[(array[num4] + array[num]) & 0xFF]);
        }
        return array2;
    }
}
