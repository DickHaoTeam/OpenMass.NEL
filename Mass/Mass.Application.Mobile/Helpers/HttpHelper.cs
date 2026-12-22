using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Mass.Common.Extensions;

namespace Mass.Application.Mobile.Helpers;

public static class HttpHelper
{
    private static readonly byte[][] Keys = [.. new string[16]
    {
        "60F1E0D1FD635362430747215CF1C2FF", "EA5B62D27D0338374852C4B9469D7AC6", "17238D55501C5F020B155FB3303591E6", "8C5CEAE0F443E006A050266F73ADD5B0", "1C02CE22FB22F0E72060217418F351F3", "9A01773FEBB0CFE0EBDBF37F4D23C27F", "43F32300BF252CC320E2572ACE766367", "07F161011B3101F1ED0301735631E734", "0454E7707A5F37565601E100406060AF", "647554BAD3100C43C16660F002CC10F3",
        "E157213170F842382032564265B0B043", "914FC59311B04151393EF6896A847636", "0710C0205D224237025323265C145FA1", "054E6F01165267025C3111F562A921E9", "722D1789E792E2CA0D5322211FD0F5AE", "91F7C751FCF671F34943430772341799"
    }.Select((string k) => k.HexToBytes())];

    public static byte[] Encrypt(string data)
 => Encrypt(Encoding.UTF8.GetBytes(data));

    public static byte[] Encrypt(byte[] bodyIn)
    {
        var num = (bodyIn.Length + 31) / 16 * 16;
        var array = new byte[num];
        Array.Copy(bodyIn, array, bodyIn.Length);
        Array.Copy(RandomBytes(16), 0, array, bodyIn.Length, Math.Min(16, num - bodyIn.Length));
        var num2 = Random.Shared.Next(Keys.Length);
        var b = (byte)((num2 << 4) | 0xC);
        var array2 = RandomBytes(16);
        var rgbKey = Keys[num2];
        using var aes = Aes.Create();
        aes.Padding = PaddingMode.None;
        aes.Mode = CipherMode.CBC;
        using ICryptoTransform cryptoTransform = aes.CreateEncryptor(rgbKey, array2);
        var array3 = cryptoTransform.TransformFinalBlock(array, 0, array.Length);
        var array4 = new byte[16 + array3.Length + 1];
        Array.Copy(array2, 0, array4, 0, 16);
        Array.Copy(array3, 0, array4, 16, array3.Length);
        array4[^1] = b;
        return array4;
    }

    public static string DecryptLogin(byte[] body)
 => Encoding.UTF8.GetString(ExtractJson(Decrypt(body)));

    public static string DecryptAuthentication(byte[] encryptedData)
 => Encoding.UTF8.GetString(ExtractJson(Decrypt(encryptedData)));

    public static byte[] Decrypt(byte[] body)
    {
        if (body.Length < 18)
        {
            throw new ArgumentException("Input body too short");
        }
        var rgbKey = PickKey(body[^1]);
        byte[] array = [.. body.Skip(16).Take(body.Length - 17)];
        byte[] rgbIV = [.. body.Take(16)];
        using var aes = Aes.Create();
        aes.Padding = PaddingMode.None;
        using ICryptoTransform cryptoTransform = aes.CreateDecryptor(rgbKey, rgbIV);
        var array2 = cryptoTransform.TransformFinalBlock(array, 0, array.Length);
        var num = array2.Length - 1;
        while (num >= 0 && array2[num] == 0)
        {
            num--;
        }
        return (num < 0) ? [] : array2[..(num + 1)];
    }

    private static byte[] ExtractJson(byte[] data)
    {
        var reader = new Utf8JsonReader(data, isFinalBlock: false, default);
        using (JsonDocument.ParseValue(ref reader))
        {
            return data.AsSpan(0, checked((int)reader.BytesConsumed)).ToArray();
        }
    }

    private static byte[] PickKey(byte query)
 => Keys[(query >> 4) & 0xF];

    private static byte[] RandomBytes(int count)
    {
        var array = new byte[count];
        Random.Shared.NextBytes(array);
        return array;
    }
}
